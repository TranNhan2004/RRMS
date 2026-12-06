using RRMS.Api.Dtos.Common;
using RRMS.Application.Models.Notifications;

namespace RRMS.Api.Dtos.V1.Notifications;

public class GetAllNotificationsRequest : FilterRequest<NotificationListItemResponse>
{
    public override FilterQueryMapRequest<NotificationListItemResponse> GetFilterRequestMap()
    {
        return new FilterQueryMapRequest<NotificationListItemResponse>()
            .Map("notificationId", item => item.NotificationId)
            .Map("title", item => item.Title)
            .Map("content", item => item.Content)
            .Map("sentAt", item => item.SentAt)
            .Map("isRead", item => item.IsRead)
            .Map("readAt", item => item.ReadAt);
    }

    public static GetAllNotificationsRequestModel ToModel(GetAllNotificationsRequest request)
    {
        return new GetAllNotificationsRequestModel
        {
            CurrentPage = request.CurrentPage,
            ItemsPerPage = request.ItemsPerPage,
            SearchGlobalText = request.SearchGlobalText,
            FilterGroup = request.BuildFilterGroup(),
            FilterCriteria = request.BuildFilterCriteria(),
            SortFields = request.BuildSortFields(),
            TimeZoneId = request.ParseTimeZone()
        };
    }
}
