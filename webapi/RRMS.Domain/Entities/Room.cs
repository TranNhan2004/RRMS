using RRMS.Domain.Enums.Rooms;

namespace RRMS.Domain.Entities;

public class Room : AuditableEntity
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public bool HasWifi { get; set; }
    public bool HasAirConditioner { get; set; }
    public float AverageRating { get; set; } = 0.0f;
    public RoomStatus Status { get; set; }
    public Guid AddressLineId { get; set; }
    public AddressLine AddressLine { get; set; } = null!;
    public Guid LandlordId { get; set; }
    public User Landlord { get; set; } = null!;
    public Guid? ApproverId { get; set; }
    public User? Approver { get; set; }
}