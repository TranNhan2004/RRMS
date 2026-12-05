using Microsoft.Extensions.Hosting;
using RRMS.Application.Interfaces.Realtime;
using RRMS.Application.Interfaces.Services.Notifications;
using RRMS.Application.Models.Notifications;
using RRMS.Domain.Constants.Realtime;
using RRMS.Domain.Exceptions;

namespace RRMS.Infrastructure.Services.Realtime;

public class NotificationSenderService : INotificationSenderService
{
    private readonly INotificationCommandService _notificationCommandService;
    private readonly IRealtimePublisher _realtimePublisher;
    private readonly IHostApplicationLifetime _applicationLifetime;
    private readonly Serilog.ILogger _logger;

    public NotificationSenderService(
        INotificationCommandService notificationCommandService,
        IRealtimePublisher realtimePublisher,
        IHostApplicationLifetime applicationLifetime,
        Serilog.ILogger logger)
    {
        _notificationCommandService = notificationCommandService;
        _realtimePublisher = realtimePublisher;
        _applicationLifetime = applicationLifetime;
        _logger = logger;
    }

    public async Task SendAsync(Guid userId, SendNotificationRequestModel model, CancellationToken cancellationToken = default)
    {
        if (model is null)
        {
            throw new UnprocessableEntityException("Recipients, title and content are required.");
        }

        var createModel = new CreateNotificationRequestModel
        {
            Title = model.Title,
            Content = model.Content,
            Data = model.Data
        };
        var notification = await _notificationCommandService.CreateNotificationAsync(userId, createModel, cancellationToken);
        await PublishAsync([notification]);
    }

    public async Task SendAsync(IReadOnlyCollection<Guid> userIds, SendNotificationRequestModel model, CancellationToken cancellationToken = default)
    {
        if (model is null)
        {
            throw new UnprocessableEntityException("Recipients, title and content are required.");
        }

        var createModel = new CreateNotificationRequestModel
        {
            Title = model.Title,
            Content = model.Content,
            Data = model.Data
        };
        var notifications = await _notificationCommandService.CreateNotificationsAsync(userIds, createModel, cancellationToken);
        await PublishAsync(notifications);
    }

    private async Task PublishAsync(IReadOnlyCollection<CreatedNotificationResponseModel> notifications)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_applicationLifetime.ApplicationStopping);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        foreach (var notification in notifications)
        {
            if (timeout.IsCancellationRequested)
            {
                _logger.Warning("Realtime notification delivery timed out; remaining messages were skipped");
                break;
            }

            try
            {
                await _realtimePublisher.PublishToUserAsync(notification.UserId, RealtimeEvents.NotificationCreated, notification.Notification, timeout.Token);
            }
            catch (Exception exception)
            {
                _logger.Warning(exception, "Realtime delivery failed for notification {NotificationId} and user {UserId}", notification.Notification.Id, notification.UserId);
            }
        }
    }
}
