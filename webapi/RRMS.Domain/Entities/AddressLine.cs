namespace RRMS.Domain.Entities;

public class AddressLine : AuditableEntity
{
    public string Details { get; set; } = null!;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public Guid WardId { get; set; }
    public Ward Ward { get; set; } = null!;
}
