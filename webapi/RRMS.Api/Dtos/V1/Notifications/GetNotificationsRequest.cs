namespace RRMS.Api.Dtos.V1.Notifications;

public class GetNotificationsRequest
{
    public int CurrentPage { get; init; } = 1;
    public int ItemsPerPage { get; init; } = 20;
    public bool UnreadOnly { get; init; }

}
