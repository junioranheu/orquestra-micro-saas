namespace Orquestra.API.Middlewares;

public sealed class RequestCorrelationMiddleware(RequestDelegate next, ILogger<RequestCorrelationMiddleware> logger)
{
    private const string HeaderName = "X-Request-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        string requestId = Guid.NewGuid().ToString("N");
        context.TraceIdentifier = requestId;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = requestId;
            return Task.CompletedTask;
        });

        long startedAt = Environment.TickCount64;

        try
        {
            await next(context);
        }
        finally
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("HTTP {Method} responded {StatusCode} in {ElapsedMs} ms. RequestId: {RequestId}", context.Request.Method, context.Response.StatusCode, Environment.TickCount64 - startedAt, requestId);
            }
        }
    }
}