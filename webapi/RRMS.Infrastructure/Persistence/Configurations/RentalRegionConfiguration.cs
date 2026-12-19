using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RRMS.Domain.Entities;

namespace RRMS.Infrastructure.Persistence.Configurations;

public class RentalRegionConfiguration : IEntityTypeConfiguration<RentalRegion>
{
    public void Configure(EntityTypeBuilder<RentalRegion> builder)
    {
        builder.ToTable("rental_regions");

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(1000);

        builder.Property(x => x.AddressLineId)
            .HasColumnName("address_line_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(x => x.LandlordId)
            .HasColumnName("landlord_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.HasIndex(x => x.Name)
            .HasDatabaseName("idx_rental_regions_name");

        builder.HasIndex(x => x.LandlordId)
            .HasDatabaseName("idx_rental_regions_landlord_id");

        builder.HasIndex(x => x.AddressLineId)
            .HasDatabaseName("idx_rental_regions_address_line_id");

        builder.HasOne(x => x.AddressLine)
            .WithMany()
            .HasForeignKey(x => x.AddressLineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Landlord)
            .WithMany()
            .HasForeignKey(x => x.LandlordId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
