namespace RRMS.Application.Models.Notifications;

public class CreatedNotificationResponseModel
{
    public Guid UserId { get; init; }
    public NotificationItemResponseModel Notification { get; init; } = null!;
}
