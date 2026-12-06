using System.Text.Json;

namespace RRMS.Application.Models.Notifications;

public class SendNotificationRequestModel
{
    public string Title { get; set; } = null!;
    public string Content { get; set; } = null!;
    public JsonElement? Data { get; set; }
}