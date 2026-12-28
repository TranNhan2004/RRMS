using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RRMS.Domain.Entities;

namespace RRMS.Infrastructure.Persistence;

public abstract class RRMSDbContext : DbContext
{
    protected RRMSDbContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<Ward> Wards => Set<Ward>();
    public DbSet<AddressLine> AddressLines => Set<AddressLine>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<UserCredential> UserCredentials => Set<UserCredential>();
    public DbSet<UserIdentity> UserIdentities => Set<UserIdentity>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<FileStorage> FileStorages => Set<FileStorage>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<Rental> Rentals => Set<Rental>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<RoomCode> RoomCodes => Set<RoomCode>();
    public DbSet<RoomCharge> RoomCharges => Set<RoomCharge>();
    public DbSet<RoomImage> RoomImages => Set<RoomImage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RRMSDbContext).Assembly);

        ConfigureBaseEntities(modelBuilder);
        ConfigureAuditableEntities(modelBuilder);
    }

    private static void ConfigureBaseEntities(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                continue;
            }

            var builder = modelBuilder.Entity(entityType.ClrType);

            builder.HasKey(nameof(BaseEntity.Id));

            builder.Property(nameof(BaseEntity.Id))
                .HasColumnName("id")
                .HasColumnType("uuid")
                .ValueGeneratedNever()
                .IsRequired();
        }
    }

    private static void ConfigureAuditableEntities(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(AuditableEntity).IsAssignableFrom(entityType.ClrType))
            {
                continue;
            }

            var builder = modelBuilder.Entity(entityType.ClrType);

            builder.Property(nameof(AuditableEntity.CreatedAt))
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            builder.Property(nameof(AuditableEntity.CreatedById))
                .HasColumnName("created_by_id")
                .HasColumnType("uuid")
                .IsRequired(false);

            builder.HasOne(nameof(AuditableEntity.CreatedBy))
                .WithMany()
                .HasForeignKey(nameof(AuditableEntity.CreatedById))
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(nameof(AuditableEntity.UpdatedAt))
                .HasColumnName("updated_at")
                .HasColumnType("timestamp with time zone")
                .IsRequired(false);

            builder.Property(nameof(AuditableEntity.UpdatedById))
                .HasColumnName("updated_by_id")
                .HasColumnType("uuid")
                .IsRequired(false);

            builder.HasOne(nameof(AuditableEntity.UpdatedBy))
                .WithMany()
                .HasForeignKey(nameof(AuditableEntity.UpdatedById))
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(nameof(AuditableEntity.DeletedAt))
                .HasColumnName("deleted_at")
                .HasColumnType("timestamp with time zone")
                .IsRequired(false);

            builder.Property(nameof(AuditableEntity.DeletedById))
                .HasColumnName("deleted_by_id")
                .HasColumnType("uuid")
                .IsRequired(false);

            builder.HasOne(nameof(AuditableEntity.DeletedBy))
                .WithMany()
                .HasForeignKey(nameof(AuditableEntity.DeletedById))
                .OnDelete(DeleteBehavior.Restrict);

            ApplySoftDeleteFilter(modelBuilder, entityType.ClrType);
        }
    }

    private static void ApplySoftDeleteFilter(ModelBuilder modelBuilder, Type entityType)
    {
        var parameter = Expression.Parameter(entityType, "entity");
        var deletedAt = Expression.Property(parameter, nameof(AuditableEntity.DeletedAt));
        var condition = Expression.Equal(deletedAt, Expression.Constant(null, typeof(DateTimeOffset?)));
        var filter = Expression.Lambda(condition, parameter);

        modelBuilder.Entity(entityType)
            .HasQueryFilter(filter);
    }
}
