using RRMS.Application.Models.Common;

namespace RRMS.Application.Models.Notifications;

public class GetAllNotificationsRequestModel : FilterQuery<NotificationItemResponseModel>
{
    public override FilterQueryMap<NotificationItemResponseModel> GetFilterQueryMap()
    {
        return new FilterQueryMap<NotificationItemResponseModel>()
            .Map("notificationId", item => item.Id)
            .Map("title", item => item.Title)
            .Map("content", item => item.Content)
            .Map("sentAt", item => item.CreatedAt)
            .Map("isRead", item => item.ReadAt != null)
            .Map("readAt", item => item.ReadAt);
    }
}
