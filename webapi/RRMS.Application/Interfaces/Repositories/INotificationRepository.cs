using RRMS.Domain.Entities;
using RRMS.Application.Models.Common;
using RRMS.Application.Models.Notifications;

namespace RRMS.Application.Interfaces.Repositories;

public interface INotificationRepository : IGenericRepository<Notification>
{
    Task<IReadOnlyList<NotificationItemResponseModel>> FindLatestForUserAsync(Guid userId, bool unreadOnly, DateTimeOffset earliest, CancellationToken cancellationToken = default);
    Task<FilterResult<NotificationItemResponseModel>> FindAllForUserAsync(Guid userId, GetAllNotificationsRequestModel request, CancellationToken cancellationToken = default);
}
