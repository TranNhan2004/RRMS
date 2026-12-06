using RRMS.Api.Dtos.Common;
using RRMS.Application.Models.Common;
using RRMS.Application.Models.Notifications;

namespace RRMS.Api.Dtos.V1.Notifications;

public class GetAllNotificationsResponse : FilterResponse<NotificationListItemResponse>
{
    public static GetAllNotificationsResponse FromModel(FilterResult<NotificationItemResponseModel> model)
    {
        return new GetAllNotificationsResponse
        {
            Items = model.Items.Select(NotificationListItemResponse.FromModel).ToArray(),
            CurrentPage = model.CurrentPage,
            ItemsPerPage = model.ItemsPerPage,
            TotalItems = model.TotalItems,
            TotalPages = model.TotalPages
        };
    }
}
