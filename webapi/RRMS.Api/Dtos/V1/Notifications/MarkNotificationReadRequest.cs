using RRMS.Application.Models.Notifications;

namespace RRMS.Api.Dtos.V1.Notifications;

public class MarkNotificationReadRequest
{
    public IReadOnlyList<Guid>? NotificationIds { get; init; }
    public bool IsAll { get; init; }

    public static MarkNotificationReadRequestModel ToModel(MarkNotificationReadRequest request)
    {
        return new MarkNotificationReadRequestModel
        {
            NotificationIds = (request.NotificationIds ?? []).Distinct().ToArray(),
            IsAll = request.IsAll
        };
    }
}
