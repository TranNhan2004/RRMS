using AwesomeAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;
using RRMS.Api.Middlewares;
using Xunit;

namespace RRMS.Api.Tests.Middlewares;

public class RealtimeOriginMiddlewareTests
{
    [Theory]
    [InlineData("https://allowed.example", "https", true)]
    [InlineData("https://other.example", "https", false)]
    [InlineData("", "https", false)]
    [InlineData("https://allowed.example", "http", false)]
    public async Task InvokeAsync_ShouldEnforceOriginAndHttps_WhenConnectingToRealtimeHub(string origin, string scheme, bool allowed)
    {
        // Arrange
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Cors:AllowedOrigins:0"] = "https://allowed.example"
        }).Build();
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(value => value.EnvironmentName).Returns("Production");
        var called = false;
        var middleware = new RealtimeOriginMiddleware(_ =>
        {
            called = true;
            return Task.CompletedTask;
        }, configuration, environment.Object);
        var context = new DefaultHttpContext();
        context.Request.Path = "/hubs/realtime";
        context.Request.Scheme = scheme;
        context.Request.Headers.Origin = origin;

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        called.Should().Be(allowed);
        if (!allowed)
        {
            context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        }
    }
}
