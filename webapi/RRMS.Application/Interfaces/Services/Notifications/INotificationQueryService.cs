using RRMS.Application.Models.Common;
using RRMS.Application.Models.Notifications;

namespace RRMS.Application.Interfaces.Services.Notifications;

public interface INotificationQueryService
{
    Task<IReadOnlyList<NotificationItemResponseModel>> GetLatestNotificationForUserAsync(
        GetLatestNotificationRequestModel request,
        CancellationToken cancellationToken = default);
    Task<FilterResult<NotificationItemResponseModel>> GetAllNotificationsAsync(
        GetAllNotificationsRequestModel request,
        CancellationToken cancellationToken = default);
}
