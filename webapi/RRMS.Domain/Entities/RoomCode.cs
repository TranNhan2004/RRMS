using RRMS.Domain.Enums.Rooms;

namespace RRMS.Domain.Entities;

public class RoomCode : AuditableEntity
{
    public string Code { get; set; } = null!;
    public string? Description { get; set; }
    public short CurrentOccupants { get; set; }
    public short MaxOccupants { get; set; }
    public RoomCodeStatus Status { get; set; }
    public Guid RoomId { get; set; }
    public Room Room { get; set; } = null!;
}