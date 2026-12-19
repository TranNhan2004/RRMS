using RRMS.Domain.Enums.Rooms;

namespace RRMS.Domain.Entities;

public class RoomCharge : AuditableEntity
{
    public decimal Charge { get; set; }
    public decimal? Deposit { get; set; }
    public decimal ElectricityCharge { get; set; }
    public decimal WaterCharge { get; set; }
    public WaterChargeType WaterChargeType { get; set; }
    public decimal? ServiceCharge { get; set; }
    public decimal? WifiCharge { get; set; }
    public decimal? RubbishCharge { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public Guid RoomId { get; set; }
    public Room Room { get; set; } = null!;
}