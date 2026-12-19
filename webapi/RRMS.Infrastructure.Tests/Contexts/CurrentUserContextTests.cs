using RRMS.Application.Interfaces.Repositories.Users;
using System.Security.Claims;
using AwesomeAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;
using RRMS.Application.Interfaces.Services.Cache;
using RRMS.Application.Models.Users;
using RRMS.Domain.Constants.Authentication;
using RRMS.Domain.Exceptions;
using RRMS.Infrastructure.Contexts;
using Xunit;

namespace RRMS.Infrastructure.Tests.Contexts;

public class CurrentUserContextTests
{
    [Fact]
    public void Properties_ShouldReturnLocalUserAndQueryOnce_WhenEnvironmentIsDevelopment()
    {
        // Arrange
        var id = Guid.NewGuid();
        var userRepository = new Mock<IUserQueryRepository>();
        userRepository.Setup(value => value.FindLocalBypassUserAsync("user@example.org", "Admin", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LocalBypassUserResponseModel
            {
                Id = id,
                UserName = "alice",
                Email = "user@example.org",
                ActiveRole = "Admin",
                Roles = ["Admin", "Tenant"]
            });
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", Guid.NewGuid().ToString()), new Claim("sessionRef", "secret")], "Session"));
        var currentUser = CreateContext(context, "Development", "user@example.org", "Admin", userRepository);

        // Act
        var idResult = currentUser.UserId;
        var requiredId = currentUser.GetRequiredUserId();
        var userName = currentUser.UserName;
        var email = currentUser.Email;
        var activeRole = currentUser.ActiveRole;
        var roles = currentUser.Roles;
        var authenticated = currentUser.IsAuthenticated;
        var session = currentUser.SessionReference;

        // Assert
        idResult.Should().Be(id);
        requiredId.Should().Be(id);
        userName.Should().Be("alice");
        email.Should().Be("user@example.org");
        activeRole.Should().Be("Admin");
        roles.Should().Equal("Admin", "Tenant");
        authenticated.Should().BeTrue();
        session.Should().BeNull();
        userRepository.Verify(value => value.FindLocalBypassUserAsync("user@example.org", "Admin", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Dev")]
    [InlineData("Test")]
    public void Properties_ShouldUseClaims_WhenEnvironmentIsNotDevelopment(string environment)
    {
        // Arrange
        var id = Guid.NewGuid();
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity([
            new Claim("sub", id.ToString()),
            new Claim("email", "claim@example.org"),
            new Claim(AuthenticationClaimTypes.UserName, "claim-user"),
            new Claim(AuthenticationClaimTypes.ActiveRole, "Tenant"),
            new Claim(ClaimTypes.Role, "Tenant"),
            new Claim(AuthenticationClaimTypes.SessionReference, "session")
        ], "Session"));
        var userRepository = new Mock<IUserQueryRepository>();
        var currentUser = CreateContext(context, environment, "local@example.org", "Admin", userRepository);

        // Act
        var userId = currentUser.GetRequiredUserId();

        // Assert
        userId.Should().Be(id);
        currentUser.UserName.Should().Be("claim-user");
        currentUser.Email.Should().Be("claim@example.org");
        currentUser.ActiveRole.Should().Be("Tenant");
        currentUser.Roles.Should().Equal("Tenant");
        currentUser.SessionReference.Should().Be("session");
        currentUser.IsAuthenticated.Should().BeTrue();
        userRepository.Verify(value => value.FindLocalBypassUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void GetRequiredUserId_ShouldRejectRequest_WhenLocalUserOrRoleIsMissing()
    {
        // Arrange
        var userRepository = new Mock<IUserQueryRepository>();
        var currentUser = CreateContext(null, "Development", "missing@example.org", "Admin", userRepository);

        // Act
        var action = () => currentUser.GetRequiredUserId();

        // Assert
        action.Should().Throw<UnauthorizedException>();
        currentUser.UserId.Should().BeNull();
        currentUser.Roles.Should().BeEmpty();
        currentUser.IsAuthenticated.Should().BeFalse();
        userRepository.Verify(value => value.FindLocalBypassUserAsync("missing@example.org", "Admin", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null, "Admin")]
    [InlineData("user@example.org", null)]
    [InlineData(" ", "Admin")]
    [InlineData(null, null)]
    public void Properties_ShouldUseClaims_WhenLocalConfigurationIsMissing(string? email, string? role)
    {
        // Arrange
        var id = Guid.NewGuid();
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity([
            new Claim("sub", id.ToString()),
            new Claim("email", "claim@example.org"),
            new Claim(AuthenticationClaimTypes.UserName, "claim-user"),
            new Claim(AuthenticationClaimTypes.ActiveRole, "Tenant"),
            new Claim(ClaimTypes.Role, "Tenant"),
            new Claim(AuthenticationClaimTypes.SessionReference, "session")
        ], "Session"));
        var userRepository = new Mock<IUserQueryRepository>();
        var currentUser = CreateContext(context, "Development", email, role, userRepository);

        // Act
        var userId = currentUser.GetRequiredUserId();

        // Assert
        userId.Should().Be(id);
        currentUser.Email.Should().Be("claim@example.org");
        currentUser.UserName.Should().Be("claim-user");
        currentUser.ActiveRole.Should().Be("Tenant");
        currentUser.Roles.Should().Equal("Tenant");
        currentUser.SessionReference.Should().Be("session");
        currentUser.IsAuthenticated.Should().BeTrue();
        userRepository.Verify(value => value.FindLocalBypassUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void UserId_ShouldReflectCurrentPrincipal_WhenIdentityChanges()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var currentUser = CreateContext(context);
        var initialUserId = currentUser.UserId;
        var id = Guid.NewGuid();
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", id.ToString())], "Session"));

        // Act
        var authenticatedUserId = currentUser.GetRequiredUserId();

        // Assert
        initialUserId.Should().BeNull();
        authenticatedUserId.Should().Be(id);
    }

    [Fact]
    public void GetRequiredUserId_ShouldRejectIdentifier_WhenLocalUserIdIsEmpty()
    {
        // Arrange
        var userRepository = new Mock<IUserQueryRepository>();
        userRepository.Setup(value => value.FindLocalBypassUserAsync("user@example.org", "Admin", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LocalBypassUserResponseModel
            {
                Id = Guid.Empty,
                Email = "user@example.org",
                ActiveRole = "Admin"
            });
        var currentUser = CreateContext(null, "Development", "user@example.org", "Admin", userRepository);

        // Act
        var action = () => currentUser.GetRequiredUserId();

        // Assert
        action.Should().Throw<UnauthorizedException>();
    }

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("invalid")]
    public void GetRequiredUserId_ShouldRejectIdentifier_WhenSubjectIsInvalid(string subject)
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", subject)], "Session"));
        var currentUser = CreateContext(context);

        // Act
        var action = () => currentUser.GetRequiredUserId();

        // Assert
        action.Should().Throw<UnauthorizedException>();
    }

    [Fact]
    public void UserId_ShouldRejectSubject_WhenPrincipalIsAnonymous()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", Guid.NewGuid().ToString())]));
        var currentUser = CreateContext(context);

        // Act
        var userId = currentUser.UserId;
        var action = () => currentUser.GetRequiredUserId();

        // Assert
        userId.Should().BeNull();
        currentUser.IsAuthenticated.Should().BeFalse();
        action.Should().Throw<UnauthorizedException>();
    }

    private static CurrentUserContext CreateContext(HttpContext? context, string environment = "Production", string? email = null, string? role = null, Mock<IUserQueryRepository>? userRepository = null)
    {
        var host = new Mock<IHostEnvironment>();
        host.SetupGet(value => value.EnvironmentName).Returns(environment);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["LocalBypass:Email"] = email,
            ["LocalBypass:ActiveRoleCode"] = role
        }).Build();
        return new CurrentUserContext(Mock.Of<Serilog.ILogger>(), new HttpContextAccessor
        {
            HttpContext = context
        }, host.Object, configuration, (userRepository ?? new Mock<IUserQueryRepository>()).Object, Mock.Of<ICacheService>());
    }
}
