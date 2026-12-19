using RRMS.Application.Interfaces.Repositories.Notifications;
using RRMS.Application.Interfaces.Contexts;
using RRMS.Application.Interfaces.Services.Cache;
using RRMS.Application.Interfaces.Services.Notifications;
using RRMS.Application.Models.Common;
using RRMS.Application.Models.Notifications;
using RRMS.Domain.Constants.CacheKeys;

namespace RRMS.Application.Services.Notifications;

public class NotificationQueryService : INotificationQueryService
{
    private readonly INotificationQueryRepository _notificationQueryRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ICacheService _cacheService;
    private readonly Serilog.ILogger _logger;

    public NotificationQueryService(
        INotificationQueryRepository notificationQueryRepository,
        ICurrentUserContext currentUserContext,
        ICacheService cacheService,
        Serilog.ILogger logger)
    {
        _notificationQueryRepository = notificationQueryRepository;
        _currentUserContext = currentUserContext;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<IReadOnlyList<NotificationItemResponseModel>> GetLatestNotificationForUserAsync(
        GetLatestNotificationRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserContext.GetRequiredUserId();
        var cacheKey = NotificationCacheKeys.GetLatestKey(currentUserId.ToString());
        var cached = await _cacheService.GetAsync<IReadOnlyList<NotificationItemResponseModel>>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return !request.IsUnreadOnly
                ? cached
                : [.. cached.Where(e => e.ReadAt is null)];
        }

        var repoResult = await _notificationQueryRepository.FindLatestForUserAsync(
            currentUserId,
            request.IsUnreadOnly,
            DateTimeOffset.UtcNow.AddDays(-10),
            cancellationToken);

        await _cacheService.SetAsync(cacheKey, repoResult, cancellationToken);

        return await _notificationQueryRepository.FindLatestForUserAsync(
            currentUserId,
            request.IsUnreadOnly,
            DateTimeOffset.UtcNow.AddDays(-10),
            cancellationToken);
    }

    public async Task<FilterResult<NotificationItemResponseModel>> GetAllNotificationsAsync(
        GetAllNotificationsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserContext.GetRequiredUserId();
        return await _notificationQueryRepository.FindAllForUserAsync(
            currentUserId,
            request,
            cancellationToken);
    }
}
