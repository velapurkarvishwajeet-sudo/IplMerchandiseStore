using IplMerchandise.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace IplMerchandise.Integration.Tests;

public sealed class ApiMiddlewareTests
{
    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task CorrelationIdMiddleware_AddsUniqueIdToEveryHttpMethod(string method)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        var middleware = new CorrelationIdMiddleware(
            _ => Task.CompletedTask,
            NullLogger<CorrelationIdMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.False(string.IsNullOrWhiteSpace(context.TraceIdentifier));
        Assert.Equal(context.TraceIdentifier, context.Response.Headers[CorrelationIdMiddleware.HeaderName]);
    }

    [Fact]
    public async Task ApiExceptionMiddleware_ReturnsSafeProblemDetailsWithoutExceptionMessage()
    {
        const string privateMessage = "sensitive-account-key-value";
        var context = new DefaultHttpContext();
        context.TraceIdentifier = "request-correlation-id";
        context.Response.Body = new MemoryStream();
        var middleware = new ApiExceptionMiddleware(
            _ => throw new InvalidOperationException(privateMessage),
            NullLogger<ApiExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        var responseBody = await reader.ReadToEndAsync();

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        Assert.Equal("request-correlation-id", context.Response.Headers[CorrelationIdMiddleware.HeaderName]);
        Assert.Contains("request-correlation-id", responseBody);
        Assert.DoesNotContain(privateMessage, responseBody);
        Assert.Contains("An unexpected error occurred.", responseBody);
    }
}
