using CheckChildcareEligibility.Admin.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace CheckChildcareEligibility.Admin.Tests.Middleware;

[TestFixture]
internal class CustomExceptionHandlerMiddlewareTests
{
    [TestCase("Service temporarily unavailable", "/Error/Error503")]
    [TestCase("Resource not found", "/Error/Error404")]
    [TestCase("Unexpected request failure", "/Error/Error500")]
    public async Task InvokeAsync_WhenHttpRequestExceptionOccurs_RedirectsToErrorAction(
        string message,
        string expectedLocation)
    {
        var context = new DefaultHttpContext();
        var middleware = new CustomExceptionHandlerMiddleware(
            _ => throw new HttpRequestException(message),
            Mock.Of<ILogger<CustomExceptionHandlerMiddleware>>());

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status302Found);
        context.Response.Headers.Location.ToString().Should().Be(expectedLocation);
    }

    [Test]
    public async Task InvokeAsync_WhenConnectionFails_RedirectsToServiceUnavailableAction()
    {
        var context = new DefaultHttpContext();
        var exception = new HttpRequestException(HttpRequestError.ConnectionError, "Connection failed");
        var middleware = new CustomExceptionHandlerMiddleware(
            _ => throw exception,
            Mock.Of<ILogger<CustomExceptionHandlerMiddleware>>());

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status302Found);
        context.Response.Headers.Location.ToString().Should().Be("/Error/Error503");
    }

    [Test]
    public async Task InvokeAsync_WhenUnexpectedExceptionOccurs_RedirectsToServerErrorAction()
    {
        var context = new DefaultHttpContext();
        var middleware = new CustomExceptionHandlerMiddleware(
            _ => throw new InvalidOperationException("Unexpected error"),
            Mock.Of<ILogger<CustomExceptionHandlerMiddleware>>());

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status302Found);
        context.Response.Headers.Location.ToString().Should().Be("/Error/Error500");
    }
}
