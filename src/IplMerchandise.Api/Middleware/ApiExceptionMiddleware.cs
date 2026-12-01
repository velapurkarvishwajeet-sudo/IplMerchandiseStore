using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace IplMerchandise.Api.Middleware;

public sealed class ApiExceptionMiddleware(
    RequestDelegate next,
    ILogger<ApiExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request processing was cancelled by the caller.");
        }
        catch (Exception exception)
        {
            logger.LogError(
                "Unhandled request exception. ExceptionType: {ExceptionType}; StackTrace: {StackTrace}",
                exception.GetType().FullName,
                exception.StackTrace);

            if (context.Response.HasStarted)
            {
                context.Abort();
                return;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";
            context.Response.Headers[CorrelationIdMiddleware.HeaderName] = context.TraceIdentifier;

            var problemDetails = new ProblemDetails
            {
                Type = "about:blank",
                Title = "An unexpected error occurred.",
                Status = StatusCodes.Status500InternalServerError
            };
            problemDetails.Extensions["correlationId"] = context.TraceIdentifier;

            var traceId = Activity.Current?.TraceId.ToString();
            if (!string.IsNullOrWhiteSpace(traceId))
                problemDetails.Extensions["traceId"] = traceId;

            await context.Response.WriteAsJsonAsync(
                problemDetails,
                contentType: "application/problem+json",
                options: null,
                cancellationToken: context.RequestAborted);
        }
    }
}
