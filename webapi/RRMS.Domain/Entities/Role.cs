namespace RRMS.Domain.Entities;

public class Role : BaseEntity
{
    public string Code { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public int OrderNumber { get; set; } = int.MaxValue;
}
