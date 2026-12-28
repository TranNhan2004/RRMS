using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using RRMS.Domain.Entities;
using Xunit;

namespace RRMS.Infrastructure.Tests.Persistence;

public class RentalAndRoomCodeConfigurationTests
{
    [Fact]
    public void Model_ShouldMapRentalsAndRoomCodes_WhenContextsAreCreated()
    {
        // Arrange
        using var context = TestQueryContext.CreateCommand();

        // Act
        var rental = context.Model.FindEntityType(typeof(Rental))!;
        var roomCode = context.Model.FindEntityType(typeof(RoomCode))!;

        // Assert
        rental.GetTableName().Should().Be("rentals");
        rental.FindProperty(nameof(Rental.RoomCodeId))!.GetColumnName().Should().Be("room_code_id");
        rental.FindProperty(nameof(Rental.RentalType))!.GetTypeMapping().Converter!.ProviderClrType.Should().Be(typeof(string));
        roomCode.GetTableName().Should().Be("room_codes");
        roomCode.FindProperty(nameof(RoomCode.CurrentOccupants))!.GetColumnName().Should().Be("current_occupants");
        roomCode.FindProperty(nameof(RoomCode.Status))!.GetTypeMapping().Converter!.ProviderClrType.Should().Be(typeof(string));
    }
}
