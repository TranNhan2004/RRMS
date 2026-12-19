namespace RRMS.Domain.Entities;

public class RentalRegion : AuditableEntity
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public Guid AddressLineId { get; set; }
    public AddressLine AddressLine { get; set; } = null!;
    public Guid LandlordId { get; set; }
    public User Landlord { get; set; } = null!;
}