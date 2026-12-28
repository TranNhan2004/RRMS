namespace RRMS.Domain.Entities;

public class RoomImage : AuditableEntity
{
    public string? Description { get; set; }
    public int OrderNumber { get; set; }
    public bool IsDefault { get; set; } = false;
    public Guid RoomId { get; set; }
    public Room Room { get; set; } = null!;
}
