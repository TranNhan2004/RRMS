using RRMS.Infrastructure.Repositories.Roles;
using RRMS.Infrastructure.Repositories.UserCredentials;
using RRMS.Infrastructure.Repositories.UserIdentities;
using RRMS.Infrastructure.Repositories.UserProfiles;
using RRMS.Infrastructure.Repositories.UserRoles;
using RRMS.Infrastructure.Repositories.Users;
using RRMS.Infrastructure.Tests.Persistence;
using AwesomeAssertions;
using Moq;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Domain.Constants.Uam;
using RRMS.Domain.Entities;
using RRMS.Domain.Enums.Uam;
using RRMS.Domain.Enums.Users;
using RRMS.Domain.Exceptions;
using RRMS.Infrastructure.Persistence;
using RRMS.Infrastructure.Services.Authentication;
using Xunit;

namespace RRMS.Infrastructure.Tests.Services.Authentication;

public class GoogleIdentityResolutionTests
{
    [Fact]
    public async Task ResolveGoogleUserAsync_ShouldCreateActiveVerifiedUser_WhenIdentityAndEmailAreNew()
    {
        // Arrange
        await using var context = CreateContext();
        context.Roles.Add(new Role
        {
            Id = Guid.NewGuid(),
            Code = RoleCodes.Tenant,
            DisplayName = "Tenant"
        });
        await context.SaveChangesAsync();
        var unit = new Mock<IUnitOfWork>();
        var service = CreateService(context, unit.Object);

        // Act
        var id = await service.ResolveGoogleUserAsync("google-sub", "New@Example.org", true);

        // Assert
        var user = context.ChangeTracker.Entries<User>().Single(entry => entry.Entity.Id == id).Entity;
        user.Status.Should().Be(UserStatus.Active);
        user.IsEmailVerified.Should().BeTrue();
        user.Email.Should().Be("new@example.org");
        context.ChangeTracker.Entries<UserIdentity>().Should().ContainSingle(entry => entry.Entity.UserId == id && entry.Entity.ProviderSubject == "google-sub" && entry.Entity.Provider == UserIdentityProvider.Google);
        context.ChangeTracker.Entries<UserRole>().Should().ContainSingle(entry => entry.Entity.UserId == id);
        unit.Verify(x => x.SaveChangesAsync(id.ToString(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResolveGoogleUserAsync_ShouldRejectAutomaticLink_WhenEmailBelongsToExistingUser()
    {
        // Arrange
        await using var context = CreateContext();
        context.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.org",
            Status = UserStatus.Active,
            IsEmailVerified = true
        });
        await context.SaveChangesAsync();
        var unit = new Mock<IUnitOfWork>();
        var service = CreateService(context, unit.Object);

        // Act
        var action = () => service.ResolveGoogleUserAsync("unknown-sub", "USER@example.org", true);

        // Assert
        await action.Should().ThrowAsync<ConflictException>();
        unit.Verify(x => x.SaveChangesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResolveGoogleUserAsync_ShouldRejectNewUser_WhenEmailIsUnverified()
    {
        // Arrange
        await using var context = CreateContext();
        var service = CreateService(context, new Mock<IUnitOfWork>().Object);

        // Act
        var action = () => service.ResolveGoogleUserAsync("unknown-sub", "user@example.org", false);

        // Assert
        await action.Should().ThrowAsync<UnauthorizedException>();
    }

    private static AuthenticationDataService CreateService(RRMSCommandDbContext context, IUnitOfWork unitOfWork)
    {
        var logger = new Mock<Serilog.ILogger>().Object;
        var queryContext = TestQueryContext.Create(context);
        return new AuthenticationDataService(
            new UserQueryRepository(logger, queryContext),
            new UserCommandRepository(logger, context),
            new UserCredentialQueryRepository(logger, queryContext),
            new UserCredentialCommandRepository(logger, context),
            new UserProfileCommandRepository(logger, context),
            new UserIdentityQueryRepository(logger, queryContext),
            new UserIdentityCommandRepository(logger, context),
            new UserRoleQueryRepository(logger, queryContext),
            new UserRoleCommandRepository(logger, context),
            new RoleQueryRepository(logger, queryContext),
            unitOfWork);
    }

    private static RRMSCommandDbContext CreateContext() => TestQueryContext.CreateCommand();
}
