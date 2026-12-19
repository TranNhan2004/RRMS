using RRMS.Application.Interfaces.Repositories.Notifications;
using RRMS.Application.Interfaces.Repositories.Users;
using System.Text;
using System.Text.Json;
using RRMS.Application.Interfaces.Contexts;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Application.Interfaces.Services.Cache;
using RRMS.Application.Interfaces.Services.Notifications;
using RRMS.Application.Models.Notifications;
using RRMS.Domain.Constants.CacheKeys;
using RRMS.Domain.Entities;
using RRMS.Domain.Exceptions;

namespace RRMS.Application.Services.Notifications;

public class NotificationCommandService : INotificationCommandService
{
    private const int MaxRecipients = 1000;
    private const int MaxTitleLength = 200;
    private const int MaxContentLength = 4000;
    private const int MaxDataBytes = 16384;

    private readonly INotificationCommandRepository _notificationCommandRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserQueryRepository _userQueryRepository;
    private readonly ICacheService _cacheService;
    private readonly Serilog.ILogger _logger;

    public NotificationCommandService(
        INotificationCommandRepository notificationCommandRepository,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork,
        IUserQueryRepository userQueryRepository,
        ICacheService cacheService,
        Serilog.ILogger logger)
    {
        _notificationCommandRepository = notificationCommandRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
        _userQueryRepository = userQueryRepository;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<CreatedNotificationResponseModel> CreateNotificationAsync(
        Guid userId,
        CreateNotificationRequestModel model,
        CancellationToken cancellationToken = default)
    {
        var notifications = await CreateNotificationsAsync([userId], model, cancellationToken);
        return notifications[0];
    }

    public async Task<IReadOnlyList<CreatedNotificationResponseModel>> CreateNotificationsAsync(
        IReadOnlyCollection<Guid> userIds,
        CreateNotificationRequestModel model,
        CancellationToken cancellationToken = default)
    {
        if (userIds is null || model is null || string.IsNullOrWhiteSpace(model.Title) || string.IsNullOrWhiteSpace(model.Content))
        {
            throw new UnprocessableEntityException("Recipients, title and content are required.");
        }

        var recipients = userIds.Distinct().ToArray();
        if (recipients.Length == 0 || recipients.Length > MaxRecipients || recipients.Contains(Guid.Empty) ||
            model.Title.Length > MaxTitleLength || model.Content.Length > MaxContentLength)
        {
            throw new UnprocessableEntityException("Notification recipients or content are invalid.");
        }

        JsonElement? data = null;
        if (model.Data is { } suppliedData)
        {
            if (suppliedData.ValueKind == JsonValueKind.Undefined)
            {
                throw new UnprocessableEntityException("Notification data is invalid JSON.");
            }

            if (suppliedData.ValueKind != JsonValueKind.Null)
            {
                if (Encoding.UTF8.GetByteCount(suppliedData.GetRawText()) > MaxDataBytes)
                {
                    throw new UnprocessableEntityException("Notification data exceeds the allowed size.");
                }

                data = suppliedData.Clone();
            }
        }

        if (await _userQueryRepository.FindActiveUserCountAsync(recipients, cancellationToken) != recipients.Length)
        {
            throw new UnprocessableEntityException("All notification recipients must be active users.");
        }

        var now = DateTimeOffset.UtcNow;
        now = now.AddTicks(-(now.Ticks % 10));
        var notifications = recipients.Select(userId => new Notification
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Title = model.Title,
            Content = model.Content,
            Data = data is null ? null : JsonDocument.Parse(data.Value.GetRawText()),
            CreatedAt = now
        }).ToArray();
        _notificationCommandRepository.AddRange(notifications);
        await _unitOfWork.SaveChangesAsync(_currentUserContext.GetRequiredUserId().ToString(), cancellationToken);

        foreach (var userId in userIds)
        {
            var cacheKey = NotificationCacheKeys.GetLatestKey(userId.ToString());
            await _cacheService.RemoveAsync(cacheKey, cancellationToken);
        }

        return [.. notifications.Select(notification => new CreatedNotificationResponseModel
        {
            UserId = notification.UserId,
            Notification = new NotificationItemResponseModel
            {
                Id = notification.Id,
                Title = notification.Title,
                Content = notification.Content,
                Data = notification.Data,
                CreatedAt = notification.CreatedAt,
                ReadAt = notification.ReadAt
            }
        })];
    }

    public async Task<MarkNotificationReadResponseModel> MarkNotificationReadAsync(
        MarkNotificationReadRequestModel request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var userId = _currentUserContext.GetRequiredUserId();
        var notificationIds = (request.NotificationIds ?? []).Distinct().ToArray();
        if (!request.IsAll && (notificationIds.Length == 0 || notificationIds.Contains(Guid.Empty)))
        {
            throw new UnprocessableEntityException("At least one valid notification ID is required when IsAll is false.");
        }

        IReadOnlyList<Notification> notifications;
        if (request.IsAll)
        {
            notifications = await _notificationCommandRepository.FindAllByConditionAsync(
                notification => notification.UserId == userId && notification.ReadAt == null,
                trackChanges: true,
                cancellationToken: cancellationToken);
        }
        else
        {
            notifications = await _notificationCommandRepository.FindAllByConditionAsync(
                notification => notification.UserId == userId && notificationIds.Contains(notification.Id),
                trackChanges: true,
                cancellationToken: cancellationToken);
            if (notifications.Count != notificationIds.Length)
            {
                throw new NotFoundException("Notification was not found.");
            }
        }

        var markedCount = 0;
        var now = DateTimeOffset.UtcNow;
        foreach (var notification in notifications)
        {
            if (notification.ReadAt is null)
            {
                notification.ReadAt = now;
                markedCount++;
            }
        }
        await _unitOfWork.SaveChangesAsync(userId.ToString(), cancellationToken);
        var cacheKey = NotificationCacheKeys.GetLatestKey(userId.ToString());
        await _cacheService.RemoveAsync(cacheKey, cancellationToken);

        return new MarkNotificationReadResponseModel
        {
            MarkedCount = markedCount
        };
    }
}
