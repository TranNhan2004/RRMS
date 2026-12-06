using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RRMS.Domain.Entities;

namespace RRMS.Infrastructure.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");

        builder.Property(x => x.Title)
            .HasColumnName("title")
            .IsRequired();

        builder.Property(x => x.Content)
            .HasColumnName("content")
            .IsRequired();

        builder.Property(x => x.Data)
            .HasColumnName("data")
            .HasColumnType("jsonb")
            .HasConversion(
                value => value == null ? null : value.RootElement.GetRawText(),
                value => value == null ? null : JsonDocument.Parse(value, default));

        builder.Property(x => x.ReadAt)
            .HasColumnName("read_at")
            .IsConcurrencyToken();

        builder.Property(x => x.UserId)
            .HasColumnName("user_id");

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("idx_notifications_user_id");

        builder.HasIndex(x => new { x.UserId, x.ReadAt })
            .HasDatabaseName("idx_notifications_user_id_read_at");

        builder.HasIndex(x => new { x.UserId, x.CreatedAt, x.Id })
            .IsDescending(false, true, true)
            .HasFilter("deleted_at IS NULL")
            .HasDatabaseName("idx_notifications_user_created_id");

        builder.HasIndex(x => x.UserId, "idx_notifications_user_unread")
            .HasFilter("read_at IS NULL AND deleted_at IS NULL")
            .HasDatabaseName("idx_notifications_user_unread");
    }
}
