using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RRMS.Domain.Entities;

namespace RRMS.Infrastructure.Persistence.Configurations;

public class RoomImageConfiguration : IEntityTypeConfiguration<RoomImage>
{
    public void Configure(EntityTypeBuilder<RoomImage> builder)
    {
        builder.ToTable("room_images");

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(255);

        builder.Property(x => x.IsDefault)
            .HasColumnName("is_default")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.OrderNumber)
            .HasColumnName("order_number")
            .HasDefaultValue(1)
            .IsRequired();

        builder.Property(x => x.RoomId)
            .HasColumnName("room_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.HasIndex(x => new { x.RoomId, x.OrderNumber })
            .HasDatabaseName("idx_room_images_room_id_order_number");

        builder.HasOne(x => x.Room)
            .WithMany()
            .HasForeignKey(x => x.RoomId)
            .HasConstraintName("fk_room_images_room_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
