using RRMS.Domain.Enums.Rooms;

namespace RRMS.Domain.Entities;

public class Rental : AuditableEntity
{
    public RentalType RentalType { get; set; }
    public decimal? DepositAmount { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public Guid RoomCodeId { get; set; }
    public RoomCode RoomCode { get; set; } = null!;
    public Guid TenantId { get; set; }
    public User Tenant { get; set; } = null!;
}