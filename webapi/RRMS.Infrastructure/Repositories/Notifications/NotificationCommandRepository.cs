using RRMS.Application.Interfaces.Repositories.Notifications;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.Notifications;

public class NotificationCommandRepository : GenericCommandRepository<Notification>, INotificationCommandRepository
{
    public NotificationCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
