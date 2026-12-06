namespace RRMS.Application.Models.Notifications;

public class MarkNotificationReadRequestModel
{
    public IReadOnlyList<Guid> NotificationIds { get; init; } = [];
    public bool IsAll { get; init; }
}
