using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RRMS.Domain.Entities;

namespace RRMS.Infrastructure.Persistence.Configurations;

public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("rooms");

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(1000);

        builder.Property(x => x.HasWifi)
            .HasColumnName("has_wifi")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.HasAirConditioner)
            .HasColumnName("has_air_conditioner")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.AverageRating)
            .HasColumnName("average_rating")
            .HasColumnType("real");

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.AddressLineId)
            .HasColumnName("address_line_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(x => x.LandlordId)
            .HasColumnName("landlord_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(x => x.ApproverId)
            .HasColumnName("approver_id")
            .HasColumnType("uuid");

        builder.HasIndex(x => x.Name)
            .HasDatabaseName("idx_rooms_name");

        builder.HasIndex(x => x.ApproverId)
            .HasDatabaseName("idx_rooms_approver_id");

        builder.HasIndex(x => x.LandlordId)
            .HasDatabaseName("idx_rooms_landlord_id");

        builder.HasIndex(x => x.AddressLineId)
            .HasDatabaseName("idx_rooms_address_line_id");

        builder.HasOne(x => x.AddressLine)
            .WithMany()
            .HasForeignKey(x => x.AddressLineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Landlord)
            .WithMany()
            .HasForeignKey(x => x.LandlordId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Approver)
            .WithMany()
            .HasForeignKey(x => x.ApproverId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
