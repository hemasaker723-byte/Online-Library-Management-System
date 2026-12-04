using OLMS.Api.Common.Security;

namespace OLMS.Api.Common.Middleware;

public sealed class SlidingSessionMiddleware
{
    private readonly RequestDelegate _next;

    public SlidingSessionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IJwtTokenService jwtService)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var jti = context.User.GetJti();
            if (!string.IsNullOrWhiteSpace(jti) && jwtService.IsRevoked(jti))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    ok = false,
                    reason = "Your session has ended. Please log in again."
                });
                return;
            }

            if (!context.Request.Path.StartsWithSegments("/api/auth/logout", StringComparison.OrdinalIgnoreCase))
            {
                var refreshed = jwtService.RefreshToken(context.User);
                if (!string.IsNullOrWhiteSpace(refreshed))
                {
                    context.Response.Headers["X-Refreshed-Token"] = refreshed;
                }
            }
        }

        await _next(context);
    }
}