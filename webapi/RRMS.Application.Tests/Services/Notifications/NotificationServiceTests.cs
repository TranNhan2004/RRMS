using RRMS.Application.Interfaces.Repositories.Notifications;
using RRMS.Application.Interfaces.Repositories.Users;
using System.Text.Json;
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

public class NotificationCreationTests
{
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task CreateNotificationsAsync_ShouldSaveOneNotificationPerDistinctUser_WhenRecipientsAreValid()
    {
        // Arrange
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var userRepository = new Mock<IUserQueryRepository>();
        userRepository.Setup(repository => repository.FindActiveUserCountAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(2);
        var repository = new Mock<INotificationCommandRepository>();
        IReadOnlyList<Notification>? notifications = null;
        repository.Setup(value => value.AddRange(It.IsAny<IReadOnlyList<Notification>>()))
            .Callback<IReadOnlyList<Notification>>(items => notifications = items).Returns<IReadOnlyList<Notification>>(items => items);
        var unitOfWork = CreateUnitOfWork();
        var cacheService = new Mock<ICacheService>();
        var service = CreateService(repository, userRepository, unitOfWork, cacheService);
        using var document = JsonDocument.Parse("{\"requestId\":42}");
        var request = new CreateNotificationRequestModel
        {
            Title = "Title",
            Content = "Content",
            Data = document.RootElement
        };

        // Act
        var result = await service.CreateNotificationsAsync([firstId, firstId, secondId], request);
        document.Dispose();

        // Assert
        notifications.Should().HaveCount(2);
        result.Select(notification => notification.UserId).Should().BeEquivalentTo(new[] { firstId, secondId });
        result.Select(notification => notification.Notification.Id).Should().OnlyHaveUniqueItems();
        result.Should().OnlyContain(notification => notification.Notification.Data!.RootElement.GetProperty("requestId").GetInt32() == 42);
        unitOfWork.Verify(value => value.SaveChangesAsync(ActorId.ToString(), It.IsAny<CancellationToken>()), Times.Once);
        cacheService.Verify(value => value.RemoveAsync(
            It.Is<CacheKeyObject>(key => key.Key == NotificationCacheKeys.GetLatestKey(firstId.ToString()).Key),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
        cacheService.Verify(value => value.RemoveAsync(
            It.Is<CacheKeyObject>(key => key.Key == NotificationCacheKeys.GetLatestKey(secondId.ToString()).Key),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateNotificationsAsync_ShouldRejectRequestWithoutSaving_WhenRecipientIsInactive()
    {
        // Arrange
        var repository = new Mock<INotificationCommandRepository>();
        var userRepository = new Mock<IUserQueryRepository>();
        userRepository.Setup(value => value.FindActiveUserCountAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(0);
        var unitOfWork = CreateUnitOfWork();
        var cacheService = new Mock<ICacheService>();
        var service = CreateService(repository, userRepository, unitOfWork, cacheService);
        var request = new CreateNotificationRequestModel
        {
            Title = "Title",
            Content = "Content"
        };

        // Act
        var action = () => service.CreateNotificationAsync(Guid.NewGuid(), request);

        // Assert
        await action.Should().ThrowAsync<UnprocessableEntityException>();
        repository.Verify(value => value.AddRange(It.IsAny<IReadOnlyList<Notification>>()), Times.Never);
        unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        cacheService.Verify(value => value.RemoveAsync(It.IsAny<CacheKeyObject>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateNotificationAsync_ShouldPropagateFailure_WhenSaveFails()
    {
        // Arrange
        var userRepository = new Mock<IUserQueryRepository>();
        userRepository.Setup(value => value.FindActiveUserCountAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var unitOfWork = new Mock<IUnitOfWork>();
        var cacheService = new Mock<ICacheService>();
        unitOfWork.Setup(value => value.SaveChangesAsync(ActorId.ToString(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Save failed"));
        var service = CreateService(new Mock<INotificationCommandRepository>(), userRepository, unitOfWork, cacheService);
        var request = new CreateNotificationRequestModel
        {
            Title = "Title",
            Content = "Content"
        };

        // Act
        var action = () => service.CreateNotificationAsync(Guid.NewGuid(), request);

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>();
        unitOfWork.Verify(value => value.SaveChangesAsync(ActorId.ToString(), It.IsAny<CancellationToken>()), Times.Once);
        cacheService.Verify(value => value.RemoveAsync(It.IsAny<CacheKeyObject>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task CreateNotificationAsync_ShouldRejectRequest_WhenTitleIsBlank(string title)
    {
        // Arrange
        var userRepository = new Mock<IUserQueryRepository>();
        var cacheService = new Mock<ICacheService>();
        var service = CreateService(new Mock<INotificationCommandRepository>(), userRepository, CreateUnitOfWork(), cacheService);
        var request = new CreateNotificationRequestModel
        {
            Title = title,
            Content = "Content"
        };

        // Act
        var action = () => service.CreateNotificationAsync(Guid.NewGuid(), request);

        // Assert
        await action.Should().ThrowAsync<UnprocessableEntityException>();
        userRepository.Verify(repository => repository.FindActiveUserCountAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
        cacheService.Verify(value => value.RemoveAsync(It.IsAny<CacheKeyObject>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Mock<IUnitOfWork> CreateUnitOfWork()
    {
        var unitOfWork = new Mock<IUnitOfWork>();
        return unitOfWork;
    }

    private static NotificationCommandService CreateService(
        Mock<INotificationCommandRepository> repository,
        Mock<IUserQueryRepository> userRepository,
        Mock<IUnitOfWork> unitOfWork,
        Mock<ICacheService> cacheService)
    {
        var currentUserContext = new Mock<ICurrentUserContext>();
        currentUserContext.Setup(value => value.GetRequiredUserId()).Returns(ActorId);
        return new NotificationCommandService(repository.Object, currentUserContext.Object, unitOfWork.Object,
            userRepository.Object, cacheService.Object, Mock.Of<Serilog.ILogger>());
    }
}
