using RRMS.Application.Interfaces.Repositories.Notifications;
using Microsoft.EntityFrameworkCore;
using RRMS.Application.Models.Common;
using RRMS.Application.Models.Notifications;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;
using RRMS.Infrastructure.Persistence.Extensions;

namespace RRMS.Infrastructure.Repositories.Notifications;

public class NotificationQueryRepository : GenericQueryRepository<Notification>, INotificationQueryRepository
{
    public NotificationQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext appDbContext)
        : base(logger, appDbContext)
    {
    }

    public async Task<IReadOnlyList<NotificationItemResponseModel>> FindLatestForUserAsync(
        Guid userId, bool unreadOnly, DateTimeOffset earliest, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<Notification>()
            .Where(notification => notification.UserId == userId &&
                notification.CreatedAt >= earliest && (!unreadOnly || notification.ReadAt == null))
            .OrderByDescending(notification => notification.CreatedAt)
            .ThenBy(notification => notification.Id)
            .Select(notification => new NotificationItemResponseModel
            {
                Id = notification.Id,
                Title = notification.Title,
                Content = notification.Content,
                Data = notification.Data,
                CreatedAt = notification.CreatedAt,
                ReadAt = notification.ReadAt
            });
        return await query.ToListAsync(cancellationToken);
    }

    public Task<FilterResult<NotificationItemResponseModel>> FindAllForUserAsync(
        Guid userId, GetAllNotificationsRequestModel request, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<Notification>()
            .Where(notification => notification.UserId == userId)
            .Select(notification => new NotificationItemResponseModel
            {
                Id = notification.Id,
                Title = notification.Title,
                Content = notification.Content,
                Data = notification.Data,
                CreatedAt = notification.CreatedAt,
                ReadAt = notification.ReadAt
            });
        if (request.SortFields.Count == 0)
        {
            request.SortFields.Add(new SortField
            {
                FieldName = "sentAt",
                IsAscending = false
            });
        }
        if (!request.SortFields.Any(field => string.Equals(field.FieldName, "notificationId", StringComparison.OrdinalIgnoreCase)))
        {
            request.SortFields.Add(new SortField
            {
                FieldName = "notificationId",
                IsAscending = true
            });
        }
        return query.ToFilterResultAsync(request, cancellationToken);
    }

}
