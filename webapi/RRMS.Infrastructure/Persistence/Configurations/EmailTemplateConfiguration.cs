using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RRMS.Domain.Entities;

namespace RRMS.Infrastructure.Persistence.Configurations;

public class EmailTemplateConfiguration : IEntityTypeConfiguration<EmailTemplate>
{
    public void Configure(EntityTypeBuilder<EmailTemplate> builder)
    {
        builder.ToTable("email_templates");

        builder.Property(x => x.TemplateKey)
            .HasColumnName("template_key")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.SubjectTemplate)
            .HasColumnName("subject_template")
            .IsRequired();

        builder.Property(x => x.BodyTemplate)
            .HasColumnName("body_template")
            .IsRequired();

        builder.HasIndex(x => x.TemplateKey)
            .IsUnique()
            .HasDatabaseName("uq_email_templates_template_key");
    }
}
