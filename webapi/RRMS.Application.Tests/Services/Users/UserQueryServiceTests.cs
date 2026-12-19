using RRMS.Application.Interfaces.Repositories.Users;
using AwesomeAssertions;
using Moq;
using RRMS.Application.Interfaces.Contexts;
using RRMS.Application.Interfaces.Services.Cache;
using RRMS.Application.Models.Users;
using RRMS.Application.Services.Users;
using RRMS.Domain.Constants.CacheKeys;
using RRMS.Domain.Exceptions;
using Xunit;

namespace RRMS.Application.Tests.Services.Users;

public class UserQueryServiceTests
{
    [Fact]
    public async Task GetCurrentUserAsync_ShouldReturnCachedUser_WhenCacheContainsUser()
    {
        // Arrange
        var id = Guid.NewGuid();
        var context = new Mock<ICurrentUserContext>();
        context.Setup(x => x.GetRequiredUserId()).Returns(id);
        context.SetupGet(x => x.ActiveRole).Returns("Admin");
        var users = new Mock<IUserQueryRepository>();
        var cache = new Mock<ICacheService>();
        var expected = new GetCurrentUserResponseModel
        {
            Id = id,
            Email = "test@example.org",
            ActiveRoleCode = "Admin"
        };
        cache.Setup(x => x.GetAsync<GetCurrentUserResponseModel>(It.IsAny<CacheKeyObject>(), CancellationToken.None)).ReturnsAsync(expected);
        var service = new UserQueryService(Mock.Of<Serilog.ILogger>(), context.Object, users.Object, cache.Object);

        // Act
        var result = await service.GetCurrentUserAsync();

        // Assert
        result.Should().BeSameAs(expected);
        users.Verify(x => x.FindCurrentUserAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        cache.Verify(x => x.SetAsync(It.IsAny<CacheKeyObject>(), It.IsAny<GetCurrentUserResponseModel>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetCurrentUserAsync_ShouldQueryAndCacheUser_WhenCacheMisses()
    {
        // Arrange
        var id = Guid.NewGuid();
        var context = new Mock<ICurrentUserContext>();
        context.Setup(x => x.GetRequiredUserId()).Returns(id);
        context.SetupGet(x => x.ActiveRole).Returns("Admin");
        var users = new Mock<IUserQueryRepository>();
        var cache = new Mock<ICacheService>();
        var expected = new GetCurrentUserResponseModel
        {
            Id = id,
            Email = "test@example.org",
            ActiveRoleCode = "Admin"
        };
        users.Setup(x => x.FindCurrentUserAsync(id, "Admin", CancellationToken.None)).ReturnsAsync(expected);
        var service = new UserQueryService(Mock.Of<Serilog.ILogger>(), context.Object, users.Object, cache.Object);

        // Act
        var result = await service.GetCurrentUserAsync();

        // Assert
        result.Should().BeSameAs(expected);
        cache.Verify(x => x.SetAsync(It.Is<CacheKeyObject>(key => key.Key == UserCacheKeys.GetCurrentUserKey(id.ToString()).Key), expected, CancellationToken.None), Times.Once);
    }

    [Theory]
    [InlineData("Tenant")]
    [InlineData(null)]
    public async Task GetCurrentUserAsync_ShouldRefreshCachedUser_WhenCachedRoleDoesNotMatch(string? cachedRole)
    {
        // Arrange
        var id = Guid.NewGuid();
        var context = new Mock<ICurrentUserContext>();
        context.Setup(x => x.GetRequiredUserId()).Returns(id);
        context.SetupGet(x => x.ActiveRole).Returns("Admin");
        var users = new Mock<IUserQueryRepository>();
        var cache = new Mock<ICacheService>();
        var cached = new GetCurrentUserResponseModel
        {
            Id = id,
            ActiveRoleCode = cachedRole!
        };
        var expected = new GetCurrentUserResponseModel
        {
            Id = id,
            ActiveRoleCode = "Admin",
            ActiveRoleName = "Administrator"
        };
        cache.Setup(x => x.GetAsync<GetCurrentUserResponseModel>(It.IsAny<CacheKeyObject>(), CancellationToken.None)).ReturnsAsync(cached);
        users.Setup(x => x.FindCurrentUserAsync(id, "Admin", CancellationToken.None)).ReturnsAsync(expected);
        var service = new UserQueryService(Mock.Of<Serilog.ILogger>(), context.Object, users.Object, cache.Object);

        // Act
        var result = await service.GetCurrentUserAsync();

        // Assert
        result.Should().BeSameAs(expected);
        cache.Verify(x => x.SetAsync(It.IsAny<CacheKeyObject>(), expected, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task GetCurrentUserAsync_ShouldThrowNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var context = new Mock<ICurrentUserContext>();
        context.Setup(x => x.GetRequiredUserId()).Returns(Guid.NewGuid());
        context.SetupGet(x => x.ActiveRole).Returns("Admin");
        var users = new Mock<IUserQueryRepository>();
        var cache = new Mock<ICacheService>();
        var service = new UserQueryService(Mock.Of<Serilog.ILogger>(), context.Object, users.Object, cache.Object);

        // Act
        var action = () => service.GetCurrentUserAsync();

        // Assert
        await action.Should().ThrowAsync<NotFoundException>();
        cache.Verify(x => x.SetAsync(It.IsAny<CacheKeyObject>(), It.IsAny<GetCurrentUserResponseModel>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
