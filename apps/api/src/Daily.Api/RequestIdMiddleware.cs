namespace Daily.Api;

public sealed class RequestIdMiddleware(RequestDelegate next, ILogger<RequestIdMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = Guid.NewGuid().ToString("N");
        context.Items["requestId"] = requestId;
        context.Response.Headers["X-Request-Id"] = requestId;
        var started = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await next(context);
        }
        finally
        {
            logger.LogInformation(
                "request completed {RequestId} {Method} {Path} {Status} {ElapsedMs}",
                requestId,
                context.Request.Method,
                context.Request.Path.Value,
                context.Response.StatusCode,
                started.ElapsedMilliseconds);
        }
    }
}
