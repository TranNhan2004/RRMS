using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;
using Xunit;

namespace RRMS.Infrastructure.Tests.Persistence;

public class RoomImageConfigurationTests
{
    [Fact]
    public void Model_ShouldMapRoomImages_WhenConfiguringEntity()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<RRMSQueryDbContext>()
            .UseNpgsql("Host=localhost;Database=test;Username=test;Password=test")
            .Options;
        using var context = new RRMSQueryDbContext(options);

        // Act
        var entity = context.Model.FindEntityType(typeof(RoomImage));

        // Assert
        entity.Should().NotBeNull();
        entity!.GetTableName().Should().Be("room_images");
        entity.FindProperty(nameof(RoomImage.Id))!.GetColumnName().Should().Be("id");
        entity.FindProperty(nameof(RoomImage.Description))!.GetColumnName().Should().Be("description");
        entity.FindProperty(nameof(RoomImage.Description))!.GetMaxLength().Should().Be(255);
        entity.FindProperty(nameof(RoomImage.Description))!.IsNullable.Should().BeTrue();
        entity.FindProperty(nameof(RoomImage.RoomId))!.GetColumnName().Should().Be("room_id");
        entity.FindProperty(nameof(RoomImage.RoomId))!.IsNullable.Should().BeFalse();
        entity.FindProperty(nameof(RoomImage.OrderNumber))!.GetColumnName().Should().Be("order_number");
        entity.FindProperty(nameof(RoomImage.OrderNumber))!.GetDefaultValue().Should().Be(1);
        entity.FindProperty(nameof(RoomImage.CreatedAt))!.GetColumnType().Should().Be("timestamp with time zone");
        entity.GetDeclaredQueryFilters().Should().NotBeEmpty();
        entity.GetIndexes().Should().Contain(index => index.GetDatabaseName() == "idx_room_images_room_id_order_number"
            && index.Properties.Select(property => property.Name).SequenceEqual(new[] { nameof(RoomImage.RoomId), nameof(RoomImage.OrderNumber) }));
        entity.GetForeignKeys().Should().Contain(key => key.Properties.Any(property => property.Name == nameof(RoomImage.RoomId))
            && key.PrincipalEntityType.ClrType == typeof(Room) && key.DeleteBehavior == DeleteBehavior.Restrict);
    }

    [Fact]
    public async Task RoomImages_ShouldExcludeSoftDeletedImages_WhenQuerying()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new RRMSCommandDbContext(options);
        var roomId = Guid.NewGuid();
        context.RoomImages.AddRange(
            new RoomImage
            {
                Id = Guid.NewGuid(),
                RoomId = roomId,
                OrderNumber = 0
            },
            new RoomImage
            {
                Id = Guid.NewGuid(),
                RoomId = roomId,
                OrderNumber = 1,
                DeletedAt = DateTimeOffset.UtcNow
            });
        await context.SaveChangesAsync();

        // Act
        var visible = await context.RoomImages.ToListAsync();
        var all = await context.RoomImages.IgnoreQueryFilters().ToListAsync();

        // Assert
        visible.Should().ContainSingle().Which.OrderNumber.Should().Be(0);
        all.Should().HaveCount(2);
    }
}
