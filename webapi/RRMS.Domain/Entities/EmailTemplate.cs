namespace RRMS.Domain.Entities;

public class EmailTemplate : AuditableEntity
{
    public string TemplateKey { get; set; } = null!;
    public string SubjectTemplate { get; set; } = null!;
    public string BodyTemplate { get; set; } = null!;
}