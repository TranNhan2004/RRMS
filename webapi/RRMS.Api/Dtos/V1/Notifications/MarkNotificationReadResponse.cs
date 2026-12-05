using RRMS.Application.Models.Notifications;

namespace RRMS.Api.Dtos.V1.Notifications;

public class MarkNotificationReadResponse
{
    public int MarkedCount { get; init; }

    public static MarkNotificationReadResponse FromModel(MarkNotificationReadResponseModel model)
    {
        return new MarkNotificationReadResponse
        {
            MarkedCount = model.MarkedCount
        };
    }
}
