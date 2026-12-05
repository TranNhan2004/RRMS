using RRMS.Application.Models.Notifications;

namespace RRMS.Application.Interfaces.Services.Notifications;

public interface INotificationSenderService
{
    Task SendAsync(Guid userId, SendNotificationRequestModel model, CancellationToken cancellationToken = default);
    Task SendAsync(IReadOnlyCollection<Guid> userIds, SendNotificationRequestModel model, CancellationToken cancellationToken = default);
}
