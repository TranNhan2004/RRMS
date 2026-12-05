using System.Text.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RRMS.Api.Controllers.V1;
using RRMS.Api.Dtos.V1.Notifications;
using RRMS.Application.Interfaces.Services.Notifications;
using RRMS.Application.Models.Common;
using RRMS.Application.Models.Notifications;
using Xunit;

namespace RRMS.Api.Tests.Controllers.V1;

public class NotificationsControllerTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FromModel_ShouldDeriveReadStatus_WhenReadAtChanges(bool isRead)
    {
        // Arrange
        var model = new NotificationItemResponseModel
        {
            Id = Guid.NewGuid(),
            Title = "Title",
            Content = "Content",
            ReadAt = isRead ? DateTimeOffset.UtcNow : null
        };

        // Act
        var latest = GetLatestNotificationResponse.FromModel(model);
        var history = NotificationListItemResponse.FromModel(model);

        // Assert
        latest.IsRead.Should().Be(isRead);
        history.IsRead.Should().Be(isRead);
        latest.ReadAt.Should().Be(model.ReadAt);
        history.ReadAt.Should().Be(model.ReadAt);
    }

    [Fact]
    public async Task GetLatestNotificationForUserAsync_ShouldReturnMappedNotifications_WhenRequested()
    {
        // Arrange
        var id = Guid.NewGuid();
        using var data = JsonDocument.Parse("{\"room\":1}");
        var queryService = new Mock<INotificationQueryService>();
        queryService.Setup(value => value.GetLatestNotificationForUserAsync(It.Is<GetLatestNotificationRequestModel>(model => model.IsUnreadOnly), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new NotificationItemResponseModel
                {
                    Id = id,
                    Title = "Title",
                    Content = "Content",
                    Data = data,
                    CreatedAt = DateTimeOffset.UtcNow
                }
            });
        var controller = new NotificationsController(queryService.Object, Mock.Of<INotificationCommandService>());
        var request = new GetLatestNotificationRequest
        {
            IsUnreadOnly = true
        };

        // Act
        var result = await controller.GetLatestNotificationForUserAsync(request);

        // Assert
        var response = result.Should().BeOfType<OkObjectResult>().Subject.Value.Should().BeOfType<GetLatestNotificationResponse[]>().Subject;
        response.Should().ContainSingle();
        response[0].NotificationId.Should().Be(id);
        response[0].Data!.Value.GetProperty("room").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task GetAllNotificationsAsync_ShouldMapPagination_WhenRequested()
    {
        // Arrange
        var queryService = new Mock<INotificationQueryService>();
        queryService.Setup(value => value.GetAllNotificationsAsync(It.Is<GetAllNotificationsRequestModel>(model => model.CurrentPage == 2 && model.ItemsPerPage == 10), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilterResult<NotificationItemResponseModel>
            {
                CurrentPage = 2,
                ItemsPerPage = 10,
                TotalItems = 12,
                TotalPages = 2
            });
        var controller = new NotificationsController(queryService.Object, Mock.Of<INotificationCommandService>());
        var request = new GetAllNotificationsRequest
        {
            CurrentPage = 2,
            ItemsPerPage = 10
        };

        // Act
        var result = await controller.GetAllNotificationsAsync(request);

        // Assert
        var response = result.Should().BeOfType<OkObjectResult>().Subject.Value.Should().BeOfType<GetAllNotificationsResponse>().Subject;
        response.TotalItems.Should().Be(12);
        response.CurrentPage.Should().Be(2);
    }

    [Fact]
    public async Task MarkNotificationReadAsync_ShouldReturnMarkedCount_WhenIdsRepeat()
    {
        // Arrange
        var id = Guid.NewGuid();
        var commandService = new Mock<INotificationCommandService>();
        commandService.Setup(value => value.MarkNotificationReadAsync(It.Is<MarkNotificationReadRequestModel>(model => model.NotificationIds.Count == 1 && model.NotificationIds[0] == id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MarkNotificationReadResponseModel
            {
                MarkedCount = 1
            });
        var controller = new NotificationsController(Mock.Of<INotificationQueryService>(), commandService.Object);
        var request = new MarkNotificationReadRequest
        {
            NotificationIds = [id, id]
        };

        // Act
        var result = await controller.MarkNotificationReadAsync(request);

        // Assert
        var response = result.Should().BeOfType<OkObjectResult>().Subject.Value.Should().BeOfType<MarkNotificationReadResponse>().Subject;
        response.MarkedCount.Should().Be(1);
    }
}
