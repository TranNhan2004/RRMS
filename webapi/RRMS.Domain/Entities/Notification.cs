using System.Text.Json;

namespace RRMS.Domain.Entities;

public class Notification : AuditableEntity
{
    public string Title { get; set; } = null!;
    public string Content { get; set; } = null!;
    public JsonDocument? Data { get; set; }
    public bool IsRead { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
}