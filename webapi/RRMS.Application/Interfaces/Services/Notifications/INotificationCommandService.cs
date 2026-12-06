using RRMS.Application.Models.Notifications;

namespace RRMS.Application.Interfaces.Services.Notifications;

public interface INotificationCommandService
{
    Task<CreatedNotificationResponseModel> CreateNotificationAsync(
        Guid userId,
        CreateNotificationRequestModel model,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CreatedNotificationResponseModel>> CreateNotificationsAsync(
        IReadOnlyCollection<Guid> userIds,
        CreateNotificationRequestModel model,
        CancellationToken cancellationToken = default);

    Task<MarkNotificationReadResponseModel> MarkNotificationReadAsync(
        MarkNotificationReadRequestModel request,
        CancellationToken cancellationToken = default);
}
