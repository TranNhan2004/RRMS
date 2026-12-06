namespace RRMS.Api.Middlewares;

public class RealtimeOriginMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;

    public RealtimeOriginMiddleware(RequestDelegate next, IConfiguration configuration, IHostEnvironment environment)
    {
        _next = next;
        _configuration = configuration;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/hubs/realtime"))
        {
            var allowedOrigins = _configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            var origin = context.Request.Headers.Origin.ToString();
            if (string.IsNullOrEmpty(origin) || !allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase) ||
                (!_environment.IsDevelopment() && !context.Request.IsHttps))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }

        await _next(context);
    }
}
