using AwesomeAssertions;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Moq;
using RRMS.Application.Interfaces.Realtime;
using RRMS.Application.Interfaces.Services.Notifications;
using RRMS.Application.Models.Notifications;
using RRMS.Domain.Constants.Realtime;
using RRMS.Infrastructure.Services.Realtime;
using Xunit;

namespace RRMS.Infrastructure.Tests.Services.Realtime;

public class NotificationSenderServiceTests
{
    [Fact]
    public async Task SendAsync_ShouldPublishCreatedNotification_WhenCreationSucceeds()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var request = new SendNotificationRequestModel
        {
            Title = "Title",
            Content = "Content",
            Data = JsonSerializer.SerializeToElement(new
            {
                roomId = 42
            })
        };
        var response = new CreatedNotificationResponseModel
        {
            UserId = userId,
            Notification = new NotificationItemResponseModel
            {
                Id = Guid.NewGuid(),
                Title = request.Title,
                Content = request.Content
            }
        };
        var commandService = new Mock<INotificationCommandService>();
        commandService.Setup(value => value.CreateNotificationAsync(userId,
            It.Is<CreateNotificationRequestModel>(model => model.Title == request.Title && model.Content == request.Content &&
                model.Data.HasValue && model.Data.Value.GetProperty("roomId").GetInt32() == 42), It.IsAny<CancellationToken>())).ReturnsAsync(response);
        var publisher = new Mock<IRealtimePublisher>();
        var service = CreateService(commandService, publisher);

        // Act
        await service.SendAsync(userId, request);

        // Assert
        publisher.Verify(value => value.PublishToUserAsync(userId, RealtimeEvents.NotificationCreated, response.Notification, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SendAsync_ShouldNotPublish_WhenCreationFails()
    {
        // Arrange
        var commandService = new Mock<INotificationCommandService>();
        commandService.Setup(value => value.CreateNotificationAsync(It.IsAny<Guid>(), It.IsAny<CreateNotificationRequestModel>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Database error"));
        var publisher = new Mock<IRealtimePublisher>();
        var service = CreateService(commandService, publisher);
        var request = new SendNotificationRequestModel
        {
            Title = "Title",
            Content = "Content"
        };

        // Act
        var action = () => service.SendAsync(Guid.NewGuid(), request);

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>();
        publisher.Verify(value => value.PublishToUserAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<NotificationItemResponseModel>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendAsync_ShouldNotPublish_WhenBatchCreationFails()
    {
        // Arrange
        var commandService = new Mock<INotificationCommandService>();
        commandService.Setup(value => value.CreateNotificationsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CreateNotificationRequestModel>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Database error"));
        var publisher = new Mock<IRealtimePublisher>();
        var service = CreateService(commandService, publisher);
        var request = new SendNotificationRequestModel
        {
            Title = "Title",
            Content = "Content"
        };

        // Act
        var action = () => service.SendAsync(new[] { Guid.NewGuid(), Guid.NewGuid() }, request);

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>();
        publisher.Verify(value => value.PublishToUserAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<NotificationItemResponseModel>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendAsync_ShouldComplete_WhenPublishingFailsAfterCreation()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var request = new SendNotificationRequestModel
        {
            Title = "Title",
            Content = "Content"
        };
        var commandService = new Mock<INotificationCommandService>();
        commandService.Setup(value => value.CreateNotificationAsync(userId, It.Is<CreateNotificationRequestModel>(model => model.Title == request.Title && model.Content == request.Content && model.Data == null), It.IsAny<CancellationToken>())).ReturnsAsync(new CreatedNotificationResponseModel
        {
            UserId = userId,
            Notification = new NotificationItemResponseModel
            {
                Id = Guid.NewGuid(),
                Title = request.Title,
                Content = request.Content
            }
        });
        var publisher = new Mock<IRealtimePublisher>();
        publisher.Setup(value => value.PublishToUserAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<NotificationItemResponseModel>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis error"));
        var service = CreateService(commandService, publisher);

        // Act
        var action = () => service.SendAsync(userId, request);

        // Assert
        await action.Should().NotThrowAsync();
    }

    [Fact]
    public async Task SendAsync_ShouldPublishRecipientSpecificPayloads_WhenMultipleNotificationsAreCreated()
    {
        // Arrange
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var request = new SendNotificationRequestModel
        {
            Title = "Title",
            Content = "Content"
        };
        var first = new CreatedNotificationResponseModel
        {
            UserId = firstId,
            Notification = new NotificationItemResponseModel
            {
                Id = Guid.NewGuid(),
                Title = request.Title,
                Content = request.Content
            }
        };
        var second = new CreatedNotificationResponseModel
        {
            UserId = secondId,
            Notification = new NotificationItemResponseModel
            {
                Id = Guid.NewGuid(),
                Title = request.Title,
                Content = request.Content
            }
        };
        var commandService = new Mock<INotificationCommandService>();
        commandService.Setup(value => value.CreateNotificationsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.Is<CreateNotificationRequestModel>(model => model.Title == request.Title && model.Content == request.Content && model.Data == null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { first, second });
        var publisher = new Mock<IRealtimePublisher>();
        var service = CreateService(commandService, publisher);

        // Act
        await service.SendAsync(new[] { firstId, secondId }, request);

        // Assert
        publisher.Verify(value => value.PublishToUserAsync(firstId, RealtimeEvents.NotificationCreated, first.Notification, It.IsAny<CancellationToken>()), Times.Once);
        publisher.Verify(value => value.PublishToUserAsync(secondId, RealtimeEvents.NotificationCreated, second.Notification, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static NotificationSenderService CreateService(Mock<INotificationCommandService> commandService, Mock<IRealtimePublisher> publisher)
    {
        return new NotificationSenderService(commandService.Object, publisher.Object, Mock.Of<IHostApplicationLifetime>(), Mock.Of<Serilog.ILogger>());
    }
}
