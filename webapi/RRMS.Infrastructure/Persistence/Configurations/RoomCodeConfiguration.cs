using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RRMS.Domain.Entities;

namespace RRMS.Infrastructure.Persistence.Configurations;

public class RoomCodeConfiguration : IEntityTypeConfiguration<RoomCode>
{
    public void Configure(EntityTypeBuilder<RoomCode> builder)
    {
        builder.ToTable("room_codes");

        builder.Property(x => x.Code)
            .HasColumnName("code")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(1000);

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.CurrentOccupants)
            .HasColumnName("current_occupants")
            .HasDefaultValue((short)0)
            .IsRequired();

        builder.Property(x => x.MaxOccupants)
            .HasColumnName("max_occupants")
            .HasDefaultValue((short)1)
            .IsRequired();

        builder.Property(x => x.RoomId)
            .HasColumnName("room_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.HasOne(x => x.Room)
            .WithMany()
            .HasForeignKey(x => x.RoomId)
            .HasConstraintName("fk_room_codes_room_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
