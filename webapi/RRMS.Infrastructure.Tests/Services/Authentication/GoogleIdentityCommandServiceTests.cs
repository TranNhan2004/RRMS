using RRMS.Infrastructure.Repositories.UserIdentities;
using RRMS.Infrastructure.Repositories.Users;
using RRMS.Infrastructure.Tests.Persistence;
using AwesomeAssertions;
using Moq;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Domain.Entities;
using RRMS.Domain.Enums.Uam;
using RRMS.Domain.Enums.Users;
using RRMS.Domain.Exceptions;
using RRMS.Infrastructure.Persistence;
using RRMS.Infrastructure.Services.Authentication;
using Xunit;

namespace RRMS.Infrastructure.Tests.Services.Authentication;

public class GoogleIdentityCommandServiceTests
{
    [Fact]
    public async Task LinkAsync_ShouldLinkIdentity_WhenAccountAndVerifiedGoogleEmailMatch()
    {
        // Arrange
        await using var context = CreateContext();
        var user = await AddUserAsync(context);
        var unit = new Mock<IUnitOfWork>();
        var service = CreateService(context, unit.Object);

        // Act
        await service.LinkAsync(user.Id, "google-sub", "USER@example.org", true);

        // Assert
        context.ChangeTracker.Entries<UserIdentity>().Should().ContainSingle(entry => entry.Entity.UserId == user.Id && entry.Entity.ProviderSubject == "google-sub" && entry.Entity.Provider == UserIdentityProvider.Google);
        unit.Verify(x => x.SaveChangesAsync(user.Id.ToString(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("other@example.org", true)]
    [InlineData("user@example.org", false)]
    public async Task LinkAsync_ShouldRejectLink_WhenGoogleEmailIsUnverifiedOrDifferent(string email, bool verified)
    {
        // Arrange
        await using var context = CreateContext();
        var user = await AddUserAsync(context);
        var unit = new Mock<IUnitOfWork>();
        var service = CreateService(context, unit.Object);

        // Act
        var action = () => service.LinkAsync(user.Id, "google-sub", email, verified);

        // Assert
        await action.Should().ThrowAsync<UnauthorizedException>();
        unit.Verify(x => x.SaveChangesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LinkAsync_ShouldRejectLink_WhenGoogleIdentityIsAlreadyAssigned()
    {
        // Arrange
        await using var context = CreateContext();
        var user = await AddUserAsync(context);
        context.UserIdentities.Add(new UserIdentity
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Provider = UserIdentityProvider.Google,
            ProviderSubject = "google-sub"
        });
        await context.SaveChangesAsync();
        var unit = new Mock<IUnitOfWork>();
        var service = CreateService(context, unit.Object);

        // Act
        var action = () => service.LinkAsync(user.Id, "google-sub", user.Email, true);

        // Assert
        await action.Should().ThrowAsync<ConflictException>();
        unit.Verify(x => x.SaveChangesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static GoogleIdentityCommandService CreateService(RRMSCommandDbContext context, IUnitOfWork unitOfWork)
    {
        var logger = new Mock<Serilog.ILogger>().Object;
        var queryContext = TestQueryContext.Create(context);
        return new GoogleIdentityCommandService(new UserCommandRepository(logger, context), new UserIdentityQueryRepository(logger, queryContext), new UserIdentityCommandRepository(logger, context), unitOfWork);
    }

    private static RRMSCommandDbContext CreateContext() => TestQueryContext.CreateCommand();
    private static async Task<User> AddUserAsync(RRMSCommandDbContext context)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.org",
            Status = UserStatus.Active,
            IsEmailVerified = true
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }
}
