using RRMS.Application.Interfaces.Repositories.Notifications;
using AwesomeAssertions;
using Moq;
using RRMS.Application.Interfaces.Contexts;
using RRMS.Application.Interfaces.Services.Cache;
using RRMS.Application.Models.Notifications;
using RRMS.Application.Services.Notifications;
using RRMS.Domain.Constants.CacheKeys;
using RRMS.Domain.Exceptions;
using Xunit;

namespace RRMS.Application.Tests.Services.Notifications;

public class NotificationQueryServiceTests
{
    [Fact]
    public async Task GetAllNotificationsAsync_ShouldFilterByCurrentUser_WhenQueryingNotifications()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var currentUserContext = new Mock<ICurrentUserContext>();
        currentUserContext.Setup(context => context.GetRequiredUserId()).Returns(userId);
        var request = new GetAllNotificationsRequestModel
        {
            CurrentPage = 2,
            ItemsPerPage = 10
        };
        var repository = new Mock<INotificationQueryRepository>();
        var cacheService = new Mock<ICacheService>();
        repository.Setup(value => value.FindAllForUserAsync(userId, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RRMS.Application.Models.Common.FilterResult<NotificationItemResponseModel>
            {
                Items =
                [
                    new NotificationItemResponseModel
                    {
                        Id = Guid.NewGuid(),
                        Title = "Title",
                        Content = "Content"
                    }
                ],
                TotalItems = 1
            });
        var service = new NotificationQueryService(
            repository.Object,
            currentUserContext.Object,
            cacheService.Object,
            Mock.Of<Serilog.ILogger>());

        // Act
        var result = await service.GetAllNotificationsAsync(request);

        // Assert
        result.Items.Should().ContainSingle();
        result.TotalItems.Should().Be(1);
        repository.Verify(value => value.FindAllForUserAsync(userId, request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void GetAllNotificationsRequestModel_ShouldRejectInvalidPage_WhenCurrentPageIsZero()
    {
        // Arrange
        const int invalidPage = 0;

        // Act
        var action = () => new GetAllNotificationsRequestModel
        {
            CurrentPage = invalidPage
        };

        // Assert
        action.Should().Throw<UnprocessableEntityException>();
    }

    [Fact]
    public async Task GetLatestNotificationForUserAsync_ShouldUseCurrentUserAndTenDayWindow_WhenRequested()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var currentUserContext = new Mock<ICurrentUserContext>();
        currentUserContext.Setup(value => value.GetRequiredUserId()).Returns(userId);
        var repository = new Mock<INotificationQueryRepository>();
        var cacheService = new Mock<ICacheService>();
        cacheService.Setup(value => value.GetAsync<IReadOnlyList<NotificationItemResponseModel>>(
                It.IsAny<CacheKeyObject>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<NotificationItemResponseModel>?)null);
        repository.Setup(value => value.FindLatestForUserAsync(userId, true, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<NotificationItemResponseModel>());
        var service = new NotificationQueryService(
            repository.Object,
            currentUserContext.Object,
            cacheService.Object,
            Mock.Of<Serilog.ILogger>());
        var request = new GetLatestNotificationRequestModel
        {
            IsUnreadOnly = true
        };

        // Act
        var before = DateTimeOffset.UtcNow.AddDays(-10);
        var result = await service.GetLatestNotificationForUserAsync(request);
        var after = DateTimeOffset.UtcNow.AddDays(-10);

        // Assert
        result.Should().BeEmpty();
        repository.Verify(value => value.FindLatestForUserAsync(userId, true,
            It.Is<DateTimeOffset>(earliest => earliest >= before && earliest <= after), It.IsAny<CancellationToken>()), Times.Exactly(2));
        cacheService.Verify(value => value.SetAsync(
            It.Is<CacheKeyObject>(key => key.Key == NotificationCacheKeys.GetLatestKey(userId.ToString()).Key),
            It.Is<IReadOnlyList<NotificationItemResponseModel>>(notifications => notifications.Count == 0),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetLatestNotificationForUserAsync_ShouldReturnUnreadCachedNotifications_WhenCacheContainsNotifications()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var currentUserContext = new Mock<ICurrentUserContext>();
        currentUserContext.Setup(value => value.GetRequiredUserId()).Returns(userId);
        var unread = new NotificationItemResponseModel
        {
            Id = Guid.NewGuid(),
            Title = "Unread",
            Content = "Content"
        };
        var read = new NotificationItemResponseModel
        {
            Id = Guid.NewGuid(),
            Title = "Read",
            Content = "Content",
            ReadAt = DateTimeOffset.UtcNow
        };
        var repository = new Mock<INotificationQueryRepository>();
        var cacheService = new Mock<ICacheService>();
        cacheService.Setup(value => value.GetAsync<IReadOnlyList<NotificationItemResponseModel>>(
                It.Is<CacheKeyObject>(key => key.Key == NotificationCacheKeys.GetLatestKey(userId.ToString()).Key),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { unread, read });
        var service = new NotificationQueryService(
            repository.Object,
            currentUserContext.Object,
            cacheService.Object,
            Mock.Of<Serilog.ILogger>());
        var request = new GetLatestNotificationRequestModel
        {
            IsUnreadOnly = true
        };

        // Act
        var result = await service.GetLatestNotificationForUserAsync(request);

        // Assert
        result.Should().ContainSingle().Which.Should().BeSameAs(unread);
        repository.Verify(value => value.FindLatestForUserAsync(
            It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
        cacheService.Verify(value => value.SetAsync(
            It.IsAny<CacheKeyObject>(),
            It.IsAny<IReadOnlyList<NotificationItemResponseModel>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetAllNotificationsAsync_ShouldPassCurrentUserAndFilters_WhenRequested()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var currentUserContext = new Mock<ICurrentUserContext>();
        currentUserContext.Setup(value => value.GetRequiredUserId()).Returns(userId);
        var request = new GetAllNotificationsRequestModel
        {
            CurrentPage = 1,
            ItemsPerPage = 20,
            SearchGlobalText = "room"
        };
        var expected = new RRMS.Application.Models.Common.FilterResult<NotificationItemResponseModel>();
        var repository = new Mock<INotificationQueryRepository>();
        var cacheService = new Mock<ICacheService>();
        repository.Setup(value => value.FindAllForUserAsync(userId, request, It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        var service = new NotificationQueryService(
            repository.Object,
            currentUserContext.Object,
            cacheService.Object,
            Mock.Of<Serilog.ILogger>());

        // Act
        var result = await service.GetAllNotificationsAsync(request);

        // Assert
        result.Should().BeSameAs(expected);
        repository.Verify(value => value.FindAllForUserAsync(userId, request, It.IsAny<CancellationToken>()), Times.Once);
    }
}
