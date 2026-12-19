using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using RRMS.Domain.Entities;
using RRMS.Domain.Enums.Users;
using RRMS.Domain.Enums.Common;
using RRMS.Domain.Enums.Uam;
using RRMS.Infrastructure.Persistence;
using Xunit;

namespace RRMS.Infrastructure.Tests.Persistence;

public class RRMSCommandDbContextTests
{
    [Fact]
    public void Model_ShouldMapEveryEntityIdAsUuid_WhenEntitiesInheritBaseEntity()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var entities = context.Model.GetEntityTypes()
            .Where(entity => typeof(BaseEntity).IsAssignableFrom(entity.ClrType))
            .ToList();

        // Assert
        entities.Should().NotBeEmpty();
        entities.Should().OnlyContain(entity => entity.FindPrimaryKey() != null);
        foreach (var entity in entities)
        {
            var id = entity.FindProperty(nameof(BaseEntity.Id));
            id.Should().NotBeNull();
            id!.GetColumnName().Should().Be("id");
            id.GetColumnType().Should().Be("uuid");
            id.ValueGenerated.Should().Be(ValueGenerated.Never);
        }
    }

    [Fact]
    public void Model_ShouldApplySoftDeleteFilterOnlyToAuditableEntities_WhenConfiguringModel()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var auditable = context.Model.FindEntityType(typeof(User));
        var baseOnly = context.Model.FindEntityType(typeof(Province));
        var auditLog = context.Model.FindEntityType(typeof(AuditLog));
        var room = context.Model.FindEntityType(typeof(Room));
        var charge = context.Model.FindEntityType(typeof(RoomCharge));
        var address = context.Model.FindEntityType(typeof(AddressLine));

        // Assert
        auditable.Should().NotBeNull();
        auditable!.GetDeclaredQueryFilters().Should().NotBeEmpty();
        baseOnly!.GetDeclaredQueryFilters().Should().BeEmpty();
        auditLog!.GetDeclaredQueryFilters().Should().BeEmpty();
        room!.FindProperty(nameof(Room.ApproverId))!.IsNullable.Should().BeTrue();
        room.FindProperty(nameof(Room.HasWifi))!.GetDefaultValue().Should().Be(true);
        room.FindProperty(nameof(Room.HasAirConditioner))!.GetDefaultValue().Should().Be(false);
        charge!.FindProperty(nameof(RoomCharge.RubbishCharge))!.GetColumnName().Should().Be("rubbish_charge");
        charge.FindProperty(nameof(RoomCharge.EndDate))!.GetColumnName().Should().Be("end_date");
        address!.FindProperty(nameof(AddressLine.Latitude))!.GetColumnName().Should().Be("latitude");
        address.FindProperty(nameof(AddressLine.Longitude))!.GetColumnName().Should().Be("longitude");
        context.Users.ToQueryString().Should().Contain("deleted_at");
        context.Users.IgnoreQueryFilters().ToQueryString().Should().NotContain("WHERE");
    }

    [Fact]
    public async Task Query_ShouldExcludeDeletedEntities_WhenDeletedAtIsSet()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new RRMSCommandDbContext(options);
        context.Users.AddRange(
            new User
            {
                Id = Guid.NewGuid(),
                Email = "active@example.com"
            },
            new User
            {
                Id = Guid.NewGuid(),
                Email = "deleted@example.com",
                DeletedAt = DateTimeOffset.UtcNow
            });
        await context.SaveChangesAsync();

        // Act
        var visible = await context.Users.ToListAsync();
        var all = await context.Users.IgnoreQueryFilters().ToListAsync();

        // Assert
        visible.Should().ContainSingle(user => user.Email == "active@example.com");
        all.Should().HaveCount(2);
    }

    [Fact]
    public void Model_ShouldMapAuditPropertiesAndRelationships_WhenEntityIsAuditable()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var entity = context.Model.FindEntityType(typeof(UserProfile));

        // Assert
        entity.Should().NotBeNull();
        entity!.FindProperty(nameof(AuditableEntity.CreatedAt))!.GetColumnType().Should().Be("timestamp with time zone");
        entity.FindProperty(nameof(AuditableEntity.DeletedAt))!.GetColumnType().Should().Be("timestamp with time zone");
        entity.FindProperty(nameof(AuditableEntity.DeletedAt))!.IsNullable.Should().BeTrue();
        entity.FindProperty(nameof(AuditableEntity.DeletedById))!.GetColumnName().Should().Be("deleted_by_id");
        entity.FindProperty(nameof(AuditableEntity.DeletedById))!.GetColumnType().Should().Be("uuid");
        entity.FindProperty(nameof(AuditableEntity.DeletedById))!.IsNullable.Should().BeTrue();
        entity.FindProperty(nameof(AuditableEntity.CreatedById))!.GetColumnType().Should().Be("uuid");
        entity.GetForeignKeys().Where(key => key.Properties.Any(property => property.Name == nameof(AuditableEntity.CreatedById) || property.Name == nameof(AuditableEntity.UpdatedById) || property.Name == nameof(AuditableEntity.DeletedById)))
            .Should().HaveCount(3).And.OnlyContain(key => key.DeleteBehavior == DeleteBehavior.Restrict);
    }

    [Fact]
    public void Model_ShouldStorePascalCaseEnumNames_WhenWritingAuthenticationEntities()
    {
        // Arrange
        using var context = CreateContext();
        var status = context.Model.FindEntityType(typeof(User))!.FindProperty(nameof(User.Status))!.GetTypeMapping().Converter!;
        var provider = context.Model.FindEntityType(typeof(UserIdentity))!.FindProperty(nameof(UserIdentity.Provider))!.GetTypeMapping().Converter!;

        // Act
        var statusValue = status.ConvertToProvider(UserStatus.Active);
        var providerValue = provider.ConvertToProvider(UserIdentityProvider.Google);

        // Assert
        statusValue.Should().Be("Active");
        providerValue.Should().Be("Google");
        status.ConvertFromProvider("ACTIVE").Should().Be(UserStatus.Active);
        provider.ConvertFromProvider("GOOGLE").Should().Be(UserIdentityProvider.Google);
    }

    [Theory]
    [InlineData(AuditAction.Create, "Create")]
    [InlineData(AuditAction.Update, "Update")]
    [InlineData(AuditAction.Delete, "Delete")]
    public void Model_ShouldStorePascalCaseAuditActions_WhenConvertingValues(
        AuditAction action, string expected)
    {
        // Arrange
        using var context = CreateContext();
        var converter = context.Model.FindEntityType(typeof(AuditLog))!.FindProperty(nameof(AuditLog.Action))!.GetTypeMapping().Converter!;

        // Act
        var providerValue = converter.ConvertToProvider(action);
        var domainValue = converter.ConvertFromProvider(expected);

        // Assert
        providerValue.Should().Be(expected);
        domainValue.Should().Be(action);
    }

    [Fact]
    public async Task Context_ShouldApplyGlobalTrackingBehavior_WhenReadingEntities()
    {
        // Arrange
        var databaseName = Guid.NewGuid().ToString();
        var commandOptions = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        var queryOptions = new DbContextOptionsBuilder<RRMSQueryDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        await using var commandContext = new RRMSCommandDbContext(commandOptions);
        await using var queryContext = new RRMSQueryDbContext(queryOptions);
        commandContext.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            Email = "tracking@example.com"
        });
        await commandContext.SaveChangesAsync();
        commandContext.ChangeTracker.Clear();

        // Act
        var commandUser = await commandContext.Users.FirstOrDefaultAsync();
        var queryUser = await queryContext.Users.FirstOrDefaultAsync();

        // Assert
        commandUser.Should().NotBeNull();
        queryUser.Should().NotBeNull();
        commandContext.Entry(commandUser!).State.Should().Be(EntityState.Unchanged);
        queryContext.Entry(queryUser!).State.Should().Be(EntityState.Detached);
    }

    private static RRMSCommandDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseNpgsql("Host=localhost;Database=tests;Username=test;Password=test")
            .Options;
        return new RRMSCommandDbContext(options);
    }
}
