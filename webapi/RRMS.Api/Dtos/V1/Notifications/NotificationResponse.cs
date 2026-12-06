using System.Text.Json;
using RRMS.Application.Models.Notifications;

namespace RRMS.Api.Dtos.V1.Notifications;

public class NotificationResponse
{
    public Guid Id { get; init; }
    public string Title { get; init; } = null!;
    public string Content { get; init; } = null!;
    public JsonElement? Data { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ReadAt { get; init; }

    public static NotificationResponse FromModel(NotificationItemResponseModel model)
    {
        return new NotificationResponse
        {
            Id = model.Id,
            Title = model.Title,
            Content = model.Content,
            Data = model.Data?.RootElement.Clone(),
            CreatedAt = model.CreatedAt,
            ReadAt = model.ReadAt
        };
    }
}
