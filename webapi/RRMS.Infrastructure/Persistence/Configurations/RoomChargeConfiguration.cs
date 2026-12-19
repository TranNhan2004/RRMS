
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RRMS.Domain.Entities;

namespace RRMS.Infrastructure.Persistence.Configurations;

public class RoomChargeConfiguration : IEntityTypeConfiguration<RoomCharge>
{
    public void Configure(EntityTypeBuilder<RoomCharge> builder)
    {
        builder.ToTable("room_charges");

        builder.Property(x => x.Charge)
            .HasColumnName("charge")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.Deposit)
            .HasColumnName("deposit")
            .HasPrecision(18, 2);

        builder.Property(x => x.ElectricityCharge)
            .HasColumnName("electricity_charge")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.WaterCharge)
            .HasColumnName("water_charge")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.WaterChargeType)
            .HasColumnName("water_charge_type")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.ServiceCharge)
            .HasColumnName("service_charge")
            .HasPrecision(18, 2);

        builder.Property(x => x.WifiCharge)
            .HasColumnName("wifi_charge")
            .HasPrecision(18, 2);

        builder.Property(x => x.RubbishCharge)
            .HasColumnName("rubbish_charge")
            .HasPrecision(18, 2);

        builder.Property(x => x.StartDate)
            .HasColumnName("start_date")
            .IsRequired();

        builder.Property(x => x.EndDate)
            .HasColumnName("end_date");

        builder.Property(x => x.RoomId)
            .HasColumnName("room_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.HasIndex(x => x.Charge)
            .HasDatabaseName("idx_room_charges_charge");

        builder.HasIndex(x => x.RoomId)
            .HasDatabaseName("idx_room_charges_room_id");

        builder.HasOne(x => x.Room)
            .WithMany()
            .HasForeignKey(x => x.RoomId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
