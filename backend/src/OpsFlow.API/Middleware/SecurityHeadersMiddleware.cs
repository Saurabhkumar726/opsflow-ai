namespace OpsFlow.API.Middleware;

public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.TryAdd("X-Content-Type-Options", "nosniff");
            headers.TryAdd("X-Frame-Options", "DENY");
            headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
            headers.TryAdd("Permissions-Policy", "geolocation=(), microphone=(), camera=()");
            headers.TryAdd("X-XSS-Protection", "0");

            var path = context.Request.Path;
            if (!path.StartsWithSegments("/hangfire") && !path.StartsWithSegments("/openapi"))
            {
                headers.TryAdd("Content-Security-Policy", "default-src 'self'; frame-ancestors 'none';");
            }

            return Task.CompletedTask;
        });

        await _next(context);
    }
}
