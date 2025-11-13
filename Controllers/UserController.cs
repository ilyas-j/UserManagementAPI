using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserManagementAPI.Models;

namespace UserManagementAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly ILogger<UsersController> _logger;

        public UsersController(AppDbContext db, ILogger<UsersController> logger)
        {
            _db = db;
            _logger = logger;
        }

        // GET: api/users (with pagination)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<User>>> GetUsers([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            try
            {
                if (pageNumber < 1 || pageSize < 1)
                    return BadRequest("Page number and page size must be greater than 0");

                var users = await _db.Users
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                return Ok(users);
            }
            catch (DbException ex)
            {
                _logger.LogError(ex, "Database error occurred while fetching users");
                return StatusCode(500, "An error occurred while retrieving users");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while fetching users");
                return StatusCode(500, "An unexpected error occurred");
            }
        }

        // GET: api/users/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<User>> GetUserById(int id)
        {
            try
            {
                if (id <= 0)
                    return BadRequest("User ID must be greater than 0");

                var user = await _db.Users.FindAsync(id);
                if (user == null)
                    return NotFound($"User with ID {id} not found");

                return Ok(user);
            }
            catch (DbException ex)
            {
                _logger.LogError(ex, "Database error occurred while fetching user {UserId}", id);
                return StatusCode(500, "An error occurred while retrieving the user");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while fetching user {UserId}", id);
                return StatusCode(500, "An unexpected error occurred");
            }
        }

        // POST: api/users
        [HttpPost]
        public async Task<ActionResult<User>> CreateUser([FromBody] CreateUserDto dto)
        {
            try
            {
                // Validate incoming DTO first
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var email = dto.Email?.Trim().ToLower() ?? string.Empty;
                var name = dto.Name?.Trim() ?? string.Empty;

                if (string.IsNullOrWhiteSpace(email))
                    return BadRequest("Email is required");

                // Check for existing email using the normalized dto email
                if (await _db.Users.AnyAsync(u => u.Email == email))
                    return BadRequest("Email already exists");

                var newUser = new User
                {
                    Name = name,
                    Email = email
                };

                _db.Users.Add(newUser);
                await _db.SaveChangesAsync();

                return CreatedAtAction(nameof(GetUserById), new { id = newUser.Id }, newUser);
            }
            catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("UNIQUE") == true)
            {
                _logger.LogWarning(ex, "Duplicate email attempted");
                return BadRequest("Email already exists in the system");
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database constraint violation");
                return BadRequest("Invalid data provided");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while creating user");
                return StatusCode(500, "An unexpected error occurred");
            }
        }

        // PUT: api/users/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserDto dto)
        {
            try
            {
                if (id <= 0)
                    return BadRequest("User ID must be greater than 0");

                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var user = await _db.Users.FindAsync(id);
                if (user == null)
                    return NotFound($"User with ID {id} not found");

                if (!string.IsNullOrWhiteSpace(dto.Name))
                    user.Name = dto.Name.Trim();

                if (!string.IsNullOrWhiteSpace(dto.Email))
                    user.Email = dto.Email.Trim().ToLower();

                // In UpdateUser method
                if (!string.IsNullOrWhiteSpace(dto.Email))
                {
                    if (await _db.Users.AnyAsync(u => u.Email == dto.Email.ToLower() && u.Id != id))
                        return BadRequest("Email already exists");
                }

                _db.Users.Update(user);
                await _db.SaveChangesAsync();

                return Ok(user);
            }
            catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("UNIQUE") == true)
            {
                _logger.LogWarning(ex, "Duplicate email attempted");
                return BadRequest("Email already exists in the system");
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database constraint violation");
                return BadRequest("Invalid data provided");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while updating user {UserId}", id);
                return StatusCode(500, "An unexpected error occurred");
            }
        }

        // DELETE: api/users/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            try
            {
                if (id <= 0)
                    return BadRequest("User ID must be greater than 0");

                var user = await _db.Users.FindAsync(id);
                if (user == null)
                    return NotFound($"User with ID {id} not found");

                _db.Users.Remove(user);
                await _db.SaveChangesAsync();

                return NoContent();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error occurred while deleting user {UserId}", id);
                return StatusCode(500, "An error occurred while deleting the user");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while deleting user {UserId}", id);
                return StatusCode(500, "An unexpected error occurred");
            }
        }
    }
}