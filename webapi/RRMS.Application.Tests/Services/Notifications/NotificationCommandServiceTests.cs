using RRMS.Application.Interfaces.Repositories.Notifications;
using RRMS.Application.Interfaces.Repositories.Users;
using System.Linq.Expressions;
using AwesomeAssertions;
using Moq;
using RRMS.Application.Interfaces.Contexts;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Application.Interfaces.Services.Cache;
using RRMS.Application.Models.Notifications;
using RRMS.Application.Services.Notifications;
using RRMS.Domain.Constants.CacheKeys;
using RRMS.Domain.Entities;
using RRMS.Domain.Exceptions;
using Xunit;

namespace RRMS.Application.Tests.Services.Notifications;

public class NotificationCommandServiceTests
{
    [Fact]
    public async Task MarkNotificationReadAsync_ShouldMarkDistinctOwnedNotifications_WhenIdsAreProvided()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var unread = CreateNotification(userId);
        var readAt = DateTimeOffset.UtcNow.AddDays(-1);
        var read = CreateNotification(userId, readAt);
        var repository = CreateRepository(unread, read);
        var unitOfWork = new Mock<IUnitOfWork>();
        var cacheService = new Mock<ICacheService>();
        var service = CreateService(userId, repository, unitOfWork, cacheService);
        var request = new MarkNotificationReadRequestModel
        {
            NotificationIds = [unread.Id, unread.Id, read.Id]
        };

        // Act
        var result = await service.MarkNotificationReadAsync(request);

        // Assert
        result.MarkedCount.Should().Be(1);
        unread.ReadAt.Should().NotBeNull();
        read.ReadAt.Should().Be(readAt);
        unitOfWork.Verify(value => value.SaveChangesAsync(userId.ToString(), It.IsAny<CancellationToken>()), Times.Once);
        cacheService.Verify(value => value.RemoveAsync(
            It.Is<CacheKeyObject>(key => key.Key == NotificationCacheKeys.GetLatestKey(userId.ToString()).Key),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MarkNotificationReadAsync_ShouldNotUpdate_WhenAnyNotificationIsNotOwned()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var unread = CreateNotification(userId);
        var other = CreateNotification(Guid.NewGuid());
        var unitOfWork = new Mock<IUnitOfWork>();
        var cacheService = new Mock<ICacheService>();
        var service = CreateService(userId, CreateRepository(unread, other), unitOfWork, cacheService);
        var request = new MarkNotificationReadRequestModel
        {
            NotificationIds = [unread.Id, other.Id]
        };

        // Act
        var action = () => service.MarkNotificationReadAsync(request);

        // Assert
        await action.Should().ThrowAsync<NotFoundException>();
        unread.ReadAt.Should().BeNull();
        other.ReadAt.Should().BeNull();
        unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        cacheService.Verify(value => value.RemoveAsync(It.IsAny<CacheKeyObject>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MarkNotificationReadAsync_ShouldRejectEmptyIds_WhenNotMarkingAll()
    {
        // Arrange
        var repository = CreateRepository();
        var unitOfWork = new Mock<IUnitOfWork>();
        var cacheService = new Mock<ICacheService>();
        var service = CreateService(Guid.NewGuid(), repository, unitOfWork, cacheService);
        var request = new MarkNotificationReadRequestModel();

        // Act
        var action = () => service.MarkNotificationReadAsync(request);

        // Assert
        await action.Should().ThrowAsync<UnprocessableEntityException>();
        repository.Verify(value => value.FindAllByConditionAsync(It.IsAny<Expression<Func<Notification, bool>>>(), null, It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
        cacheService.Verify(value => value.RemoveAsync(It.IsAny<CacheKeyObject>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MarkNotificationReadAsync_ShouldMarkOnlyCurrentUsersUnreadNotifications_WhenIsAllIsTrue()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var unread = CreateNotification(userId);
        var other = CreateNotification(Guid.NewGuid());
        var cacheService = new Mock<ICacheService>();
        var service = CreateService(userId, CreateRepository(unread, other), new Mock<IUnitOfWork>(), cacheService);
        var request = new MarkNotificationReadRequestModel
        {
            IsAll = true
        };

        // Act
        var result = await service.MarkNotificationReadAsync(request);

        // Assert
        result.MarkedCount.Should().Be(1);
        unread.ReadAt.Should().NotBeNull();
        other.ReadAt.Should().BeNull();
        cacheService.Verify(value => value.RemoveAsync(
            It.Is<CacheKeyObject>(key => key.Key == NotificationCacheKeys.GetLatestKey(userId.ToString()).Key),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Notification CreateNotification(Guid userId, DateTimeOffset? readAt = null)
    {
        return new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "Title",
            Content = "Content",
            ReadAt = readAt
        };
    }

    private static Mock<INotificationCommandRepository> CreateRepository(params Notification[] notifications)
    {
        var repository = new Mock<INotificationCommandRepository>();
        repository.Setup(value => value.FindFirstByConditionAsync(It.IsAny<Expression<Func<Notification, bool>>>(), null, true, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<Notification, bool>> filter, IReadOnlyList<Expression<Func<Notification, object?>>>? _,
                bool _, bool _, CancellationToken _) => notifications.FirstOrDefault(filter.Compile()));
        repository.Setup(value => value.FindAllByConditionAsync(It.IsAny<Expression<Func<Notification, bool>>>(), null, true, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<Notification, bool>> filter, IReadOnlyList<Expression<Func<Notification, object?>>>? _,
                bool _, bool _, CancellationToken _) => (IReadOnlyList<Notification>)notifications.Where(filter.Compile()).ToArray());
        return repository;
    }

    private static NotificationCommandService CreateService(
        Guid userId,
        Mock<INotificationCommandRepository> repository,
        Mock<IUnitOfWork> unitOfWork,
        Mock<ICacheService> cacheService)
    {
        var currentUserContext = new Mock<ICurrentUserContext>();
        currentUserContext.Setup(value => value.GetRequiredUserId()).Returns(userId);
        return new NotificationCommandService(
            repository.Object,
            currentUserContext.Object,
            unitOfWork.Object,
            Mock.Of<IUserQueryRepository>(),
            cacheService.Object,
            Mock.Of<Serilog.ILogger>());
    }
}
