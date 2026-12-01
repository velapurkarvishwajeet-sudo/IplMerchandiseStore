using System.Diagnostics;

namespace IplMerchandise.Api.Middleware;

public sealed class CorrelationIdMiddleware(
    RequestDelegate next,
    ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = Guid.NewGuid().ToString("N");
        context.TraceIdentifier = correlationId;
        context.Response.Headers[HeaderName] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        var activity = Activity.Current;
        using var loggingScope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = correlationId,
            ["TraceId"] = activity?.TraceId.ToString(),
            ["SpanId"] = activity?.SpanId.ToString()
        });

        var stopwatch = Stopwatch.StartNew();
        try
        {
            await next(context);
        }
        finally
        {
            var route = context.GetEndpoint()?.Metadata.GetMetadata<RouteEndpoint>()?.RoutePattern.RawText
                ?? "unmatched";
            var statusCode = context.Response.StatusCode;
            var elapsedMilliseconds = stopwatch.Elapsed.TotalMilliseconds;

            if (context.RequestAborted.IsCancellationRequested)
            {
                logger.LogInformation(
                    "HTTP request was aborted. Method: {HttpMethod}; Route: {Route}; ElapsedMs: {ElapsedMs}",
                    context.Request.Method,
                    route,
                    elapsedMilliseconds);
            }
            else if (statusCode >= StatusCodes.Status500InternalServerError)
            {
                logger.LogError(
                    "HTTP request completed with a server error. Method: {HttpMethod}; Route: {Route}; StatusCode: {StatusCode}; ElapsedMs: {ElapsedMs}",
                    context.Request.Method,
                    route,
                    statusCode,
                    elapsedMilliseconds);
            }
            else if (statusCode is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden or StatusCodes.Status429TooManyRequests)
            {
                logger.LogWarning(
                    "HTTP request was rejected or throttled. Method: {HttpMethod}; Route: {Route}; StatusCode: {StatusCode}; ElapsedMs: {ElapsedMs}",
                    context.Request.Method,
                    route,
                    statusCode,
                    elapsedMilliseconds);
            }
            else
            {
                logger.LogInformation(
                    "HTTP request completed. Method: {HttpMethod}; Route: {Route}; StatusCode: {StatusCode}; ElapsedMs: {ElapsedMs}",
                    context.Request.Method,
                    route,
                    statusCode,
                    elapsedMilliseconds);
            }
        }
    }
}
