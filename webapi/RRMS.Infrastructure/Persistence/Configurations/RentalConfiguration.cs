using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RRMS.Domain.Entities;

namespace RRMS.Infrastructure.Persistence.Configurations;

public class RentalConfiguration : IEntityTypeConfiguration<Rental>
{
    public void Configure(EntityTypeBuilder<Rental> builder)
    {
        builder.ToTable("rentals");

        builder.Property(x => x.RentalType)
            .HasColumnName("rental_type")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.DepositAmount)
            .HasColumnName("deposit_amount")
            .HasPrecision(18, 2);

        builder.Property(x => x.StartDate)
            .HasColumnName("start_date")
            .IsRequired();

        builder.Property(x => x.EndDate)
            .HasColumnName("end_date");

        builder.Property(x => x.RoomCodeId)
            .HasColumnName("room_code_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(x => x.TenantId)
            .HasColumnName("tenant_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.HasOne(x => x.RoomCode)
            .WithMany()
            .HasForeignKey(x => x.RoomCodeId)
            .HasConstraintName("fk_rentals_room_code_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Tenant)
            .WithMany()
            .HasForeignKey(x => x.TenantId)
            .HasConstraintName("fk_rentals_tenant_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
