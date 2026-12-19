namespace RRMS.Domain.Entities;

public class RoomImage : AuditableEntity
{
    public string? Description { get; set; }
    public Guid RoomId { get; set; }
    public Room Room { get; set; } = null!;
    public int SortOrder { get; set; }
}
