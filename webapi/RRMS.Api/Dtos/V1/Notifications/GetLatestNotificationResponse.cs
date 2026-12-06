using System.Text.Json;
using RRMS.Application.Models.Notifications;

namespace RRMS.Api.Dtos.V1.Notifications;

public class GetLatestNotificationResponse
{
    public Guid NotificationId { get; init; }
    public string Title { get; init; } = null!;
    public string Content { get; init; } = null!;
    public JsonElement? Data { get; init; }
    public DateTimeOffset SentAt { get; init; }
    public bool IsRead { get; init; }
    public DateTimeOffset? ReadAt { get; init; }

    public static GetLatestNotificationResponse FromModel(NotificationItemResponseModel model)
    {
        return new GetLatestNotificationResponse
        {
            NotificationId = model.Id,
            Title = model.Title,
            Content = model.Content,
            Data = model.Data?.RootElement.Clone(),
            SentAt = model.CreatedAt,
            IsRead = model.ReadAt is not null,
            ReadAt = model.ReadAt
        };
    }
}
