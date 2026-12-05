using RRMS.Application.Models.Notifications;

namespace RRMS.Api.Dtos.V1.Notifications;

public class GetLatestNotificationRequest
{
    public bool IsUnreadOnly { get; init; }

    public static GetLatestNotificationRequestModel ToModel(GetLatestNotificationRequest request)
    {
        return new GetLatestNotificationRequestModel
        {
            IsUnreadOnly = request.IsUnreadOnly
        };
    }
}
