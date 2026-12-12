using AwesomeAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using System.Security.Claims;
using RRMS.Application.Interfaces.Contexts;
using Microsoft.Extensions.Options;
using RRMS.Infrastructure.Options;
using RRMS.Infrastructure.Services.Csrf;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using RRMS.Api.Extensions;
using RRMS.Domain.Constants.Authentication;
using Xunit;

namespace RRMS.Api.Tests.Extensions;

public class DevelopmentSecurityTests
{
    [Theory]
    [InlineData("Development", "user@example.org", "Admin", DevelopmentAuthenticationHandler.SchemeName)]
    [InlineData("Development", null, null, AuthenticationSchemes.Session)]
    [InlineData("Development", null, "Admin", AuthenticationSchemes.Session)]
    [InlineData("Development", "user@example.org", " ", AuthenticationSchemes.Session)]
    [InlineData("Production", "user@example.org", "Admin", AuthenticationSchemes.Session)]
    [InlineData("Dev", "user@example.org", "Admin", AuthenticationSchemes.Session)]
    public async Task AddApplicationAuthentication_ShouldChooseScheme_WhenEnvironmentIsConfigured(string environmentName, string? email, string? role, string expectedScheme)
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Mock.Of<IHostEnvironment>(environment => environment.EnvironmentName == environmentName));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Auth:Session:ExternalExpiration"] = "00:05:00",
            ["LocalBypass:Email"] = email,
            ["LocalBypass:ActiveRoleCode"] = role
        }).Build();
        services.AddApplicationAuthentication(configuration);
        using var provider = services.BuildServiceProvider();

        // Act
        var scheme = await provider.GetRequiredService<IAuthenticationSchemeProvider>().GetDefaultAuthenticateSchemeAsync();

        // Assert
        scheme!.Name.Should().Be(expectedScheme);
    }

    [Theory]
    [InlineData("Development", true)]
    [InlineData("Production", false)]
    [InlineData("Dev", false)]
    public async Task DevelopmentAuthenticationHandler_ShouldAuthenticateOnly_WhenEnvironmentIsDevelopment(string environmentName, bool expectedSuccess)
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Mock.Of<IHostEnvironment>(environment => environment.EnvironmentName == environmentName));
        services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(DevelopmentAuthenticationHandler.SchemeName, _ => { });
        services.AddSingleton(Mock.Of<ICurrentUserContext>(user => user.GetRequiredUserId() == Guid.Parse("1c708a1b-9220-4cb2-8a92-dc396109937e") && user.ActiveRole == "Admin"));
        using var provider = services.BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = provider };

        // Act
        var result = await context.AuthenticateAsync(DevelopmentAuthenticationHandler.SchemeName);

        // Assert
        result.Succeeded.Should().Be(expectedSuccess);
        if (expectedSuccess)
        {
            result.Principal!.Identity!.IsAuthenticated.Should().BeTrue();
            result.Principal.FindFirstValue(ClaimTypes.NameIdentifier).Should().Be("1c708a1b-9220-4cb2-8a92-dc396109937e");
            result.Principal.FindFirstValue(ClaimTypes.Role).Should().Be("Admin");
        }
    }

    [Theory]
    [InlineData("Admin", true)]
    [InlineData("Tenant", false)]
    public async Task DevelopmentAuthenticationHandler_ShouldAuthorizeAdmin_WhenActiveRoleMatches(string activeRole, bool expectedSuccess)
    {
        // Arrange
        var userId = Guid.NewGuid();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        services.AddSingleton(Mock.Of<IHostEnvironment>(environment => environment.EnvironmentName == "Development"));
        services.AddSingleton(Mock.Of<ICurrentUserContext>(user => user.GetRequiredUserId() == userId
            && user.ActiveRole == activeRole && user.UserName == "alice" && user.Email == "alice@example.org"));
        services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(DevelopmentAuthenticationHandler.SchemeName, _ => { });
        using var provider = services.BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = provider };
        var authentication = await context.AuthenticateAsync(DevelopmentAuthenticationHandler.SchemeName);
        var policy = new AuthorizationPolicyBuilder().RequireRole("Admin").Build();
        var principal = authentication.Principal!;

        // Act
        var result = await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(principal, null, policy);

        // Assert
        result.Succeeded.Should().Be(expectedSuccess);
        principal.FindFirstValue(AuthenticationClaimTypes.Subject).Should().Be(userId.ToString());
        principal.FindFirstValue(AuthenticationClaimTypes.UserName).Should().Be("alice");
        principal.FindFirstValue("email").Should().Be("alice@example.org");
        principal.FindFirstValue(AuthenticationClaimTypes.ActiveRole).Should().Be(activeRole);
        principal.FindFirstValue(ClaimTypes.Role).Should().Be(activeRole);
        principal.FindFirstValue("authMethod").Should().Be("local-development");
        principal.FindFirstValue(AuthenticationClaimTypes.SessionReference).Should().Be($"local-development:{userId}");
    }

    [Fact]
    public async Task DevelopmentAuthenticationHandler_ShouldFailAuthentication_WhenActiveRoleIsMissing()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Mock.Of<IHostEnvironment>(environment => environment.EnvironmentName == "Development"));
        var userId = Guid.NewGuid();
        services.AddSingleton(Mock.Of<ICurrentUserContext>(user => user.GetRequiredUserId() == userId));
        services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(DevelopmentAuthenticationHandler.SchemeName, _ => { });
        using var provider = services.BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = provider };

        // Act
        var result = await context.AuthenticateAsync(DevelopmentAuthenticationHandler.SchemeName);

        // Assert
        result.Succeeded.Should().BeFalse();
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    [InlineData("Dev")]
    public async Task UseApplicationCsrf_ShouldRejectInvalidToken_WhenEnvironmentIsConfigured(string environmentName)
    {
        // Arrange
        var environment = Mock.Of<IHostEnvironment>(value => value.EnvironmentName == environmentName);
        var antiforgery = new Mock<IAntiforgery>();
        antiforgery.Setup(value => value.ValidateRequestAsync(It.IsAny<HttpContext>()))
            .ThrowsAsync(new AntiforgeryValidationException("invalid"));
        var services = new ServiceCollection();
        services.AddSingleton(new CsrfService(antiforgery.Object, Options.Create(new CsrfOptions()), environment));
        using var provider = services.BuildServiceProvider();
        var app = new ApplicationBuilder(provider);
        app.UseApplicationCsrf();
        app.Run(context => { context.Response.StatusCode = StatusCodes.Status204NoContent; return Task.CompletedTask; });
        var context = new DefaultHttpContext { RequestServices = provider };
        context.Request.Method = "POST";
        context.Response.Body = new MemoryStream();
        context.SetEndpoint(new Endpoint(_ => Task.CompletedTask, EndpointMetadataCollection.Empty, "test"));

        // Act
        await app.Build()(context);

        // Assert
        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        antiforgery.Verify(value => value.ValidateRequestAsync(context), Times.Once);
    }
    [Fact]
    public async Task GetAndStoreTokens_ShouldIssueAndValidateToken_WhenDevelopmentUserIsAuthenticated()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Mock.Of<IHostEnvironment>(environment => environment.EnvironmentName == "Development"));
        services.AddSingleton(Mock.Of<ICurrentUserContext>(user => user.GetRequiredUserId() == userId && user.ActiveRole == "Admin"));
        services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
        services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(DevelopmentAuthenticationHandler.SchemeName, _ => { });
        services.AddAntiforgery(options => options.HeaderName = "X-XSRF-TOKEN");
        using var provider = services.BuildServiceProvider();
        var antiforgery = provider.GetRequiredService<IAntiforgery>();
        var getContext = new DefaultHttpContext
        {
            RequestServices = provider
        };
        var authentication = await getContext.AuthenticateAsync(DevelopmentAuthenticationHandler.SchemeName);
        getContext.User = authentication.Principal!;

        // Act
        var tokens = antiforgery.GetAndStoreTokens(getContext);
        var cookie = getContext.Response.Headers.SetCookie.ToString().Split(';')[0];
        var postContext = new DefaultHttpContext
        {
            RequestServices = provider,
            User = getContext.User
        };
        postContext.Request.Method = "POST";
        postContext.Request.Headers.Cookie = cookie;
        postContext.Request.Headers["X-XSRF-TOKEN"] = tokens.RequestToken;
        var valid = await antiforgery.IsRequestValidAsync(postContext);

        // Assert
        tokens.RequestToken.Should().NotBeNullOrEmpty();
        valid.Should().BeTrue();
    }
}
