using System.Diagnostics;
using Microsoft.Azure.Cosmos;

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
        catch (CosmosOperationCanceledException)
        {
            logger.LogDebug("Cosmos operation was cancelled.");
        }
        catch (OperationCanceledException)
        {
            logger.LogDebug("Request processing was cancelled.");
        }
        catch (Exception exception)
        {
            if (exception is CosmosException cosmosException)
            {
                logger.LogError(
                    "Unhandled Cosmos DB request failure. StatusCode: {CosmosStatusCode}; SubStatusCode: {CosmosSubStatusCode}; ActivityId: {CosmosActivityId}; RetryAfterMs: {RetryAfterMs}; StackTrace: {StackTrace}",
                    (int)cosmosException.StatusCode,
                    (int)cosmosException.SubStatusCode,
                    cosmosException.ActivityId,
                    cosmosException.RetryAfter?.TotalMilliseconds,
                    exception.StackTrace);
            }
            else
            {
                logger.LogError(
                    "Unhandled request exception. ExceptionType: {ExceptionType}; StackTrace: {StackTrace}",
                    exception.GetType().FullName,
                    exception.StackTrace);
            }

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
