using System.Text.Json;

namespace RRMS.Application.Models.Notifications;

public class NotificationItemResponseModel
{
    public Guid Id { get; init; }
    public string Title { get; init; } = null!;
    public string Content { get; init; } = null!;
    public JsonDocument? Data { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ReadAt { get; init; }
}
