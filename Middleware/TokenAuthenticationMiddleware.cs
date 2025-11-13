using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace UserManagementAPI.Middleware
{
    public class TokenAuthenticationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<TokenAuthenticationMiddleware> _logger;
        private readonly string _validToken;

        public TokenAuthenticationMiddleware(RequestDelegate next, ILogger<TokenAuthenticationMiddleware> logger, IConfiguration config)
        {
            _next = next;
            _logger = logger;
            _validToken = config["Auth:ValidToken"] ?? string.Empty;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // If no token configured, allow (change policy if you want to require token always)
            if (string.IsNullOrEmpty(_validToken))
            {
                await _next(context);
                return;
            }

            var header = context.Request.Headers["Authorization"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Missing or malformed Authorization header");
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsync("Unauthorized");
                return;
            }

            var token = header.Substring("Bearer ".Length).Trim();
            if (!string.Equals(token, _validToken, StringComparison.Ordinal))
            {
                _logger.LogWarning("Invalid token");
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsync("Unauthorized");
                return;
            }

            await _next(context);
        }
    }
}