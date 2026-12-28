using AwesomeAssertions;
using Moq;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Repositories.Rentals;
using RRMS.Infrastructure.Tests.Persistence;
using Xunit;

namespace RRMS.Infrastructure.Tests.Repositories;

public class RentalRepositoryTests
{
    [Fact]
    public async Task FindFirstByConditionAsync_ShouldReturnRental_WhenRentalWasAdded()
    {
        // Arrange
        await using var commandContext = TestQueryContext.CreateCommand();
        await using var queryContext = TestQueryContext.Create(commandContext);
        var commandRepository = new RentalCommandRepository(Mock.Of<Serilog.ILogger>(), commandContext);
        var queryRepository = new RentalQueryRepository(Mock.Of<Serilog.ILogger>(), queryContext);
        var rental = new Rental
        {
            Id = Guid.NewGuid(),
            RoomCodeId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            StartDate = new DateOnly(2026, 1, 1)
        };
        commandRepository.Add(rental);
        await commandContext.SaveChangesAsync();

        // Act
        var result = await queryRepository.FindFirstByConditionAsync(item => item.Id == rental.Id);

        // Assert
        result.Should().NotBeNull();
        result!.TenantId.Should().Be(rental.TenantId);
    }
}
