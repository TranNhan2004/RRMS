using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using RRMS.Application.Models.Common;
using RRMS.Application.Models.Rooms;
using RRMS.Domain.Entities;
using RRMS.Domain.Enums.Common;
using RRMS.Domain.Enums.Rooms;
using RRMS.Infrastructure.Persistence;
using RRMS.Infrastructure.Repositories.Rooms;
using RRMS.Infrastructure.Tests.Persistence;
using Xunit;

namespace RRMS.Infrastructure.Tests.Repositories;

public class RoomQueryRepositoryTests
{
    [Fact]
    public async Task FindFilteredRoomsForTenantAsync_ShouldFilterAvailabilityAndReturnActiveCharge_WhenCodesAndChargesVary()
    {
        // Arrange
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>().UseInMemoryDatabase(databaseName).Options;
        await using var context = new RRMSCommandDbContext(options);
        var landlord = new User { Id = Guid.NewGuid(), Email = "landlord@example.org" };
        var profile = new UserProfile { Id = Guid.NewGuid(), UserId = landlord.Id, FirstName = "Lan" };
        var province = new Province { Id = Guid.NewGuid(), Name = "Province", ProvinceCode = "01", ShortName = "P", Code = "P", PlaceType = "Province", Country = "VN" };
        var ward = new Ward { Id = Guid.NewGuid(), Name = "Ward", WardCode = "001", ProvinceId = province.Id };
        var address = new AddressLine { Id = Guid.NewGuid(), Details = "Street", WardId = ward.Id };
        var room = new Room { Id = Guid.NewGuid(), Name = "Room", LandlordId = landlord.Id, AddressLineId = address.Id };
        var unavailable = new Room { Id = Guid.NewGuid(), Name = "Full", LandlordId = landlord.Id, AddressLineId = address.Id };
        var noCharge = new Room { Id = Guid.NewGuid(), Name = "No charge", LandlordId = landlord.Id, AddressLineId = address.Id };
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime);
        var image = new RoomImage { Id = Guid.NewGuid(), RoomId = room.Id, IsDefault = true };
        context.AddRange(landlord, profile, province, ward, address, room, unavailable, noCharge, image,
            new RoomImage { Id = Guid.NewGuid(), RoomId = room.Id, IsDefault = false },
            new RoomCode { Id = Guid.NewGuid(), RoomId = room.Id, Code = "A", Status = RoomCodeStatus.Shared },
            new RoomCode { Id = Guid.NewGuid(), RoomId = unavailable.Id, Code = "B", Status = RoomCodeStatus.Full },
            new RoomCode { Id = Guid.NewGuid(), RoomId = unavailable.Id, Code = "C", Status = RoomCodeStatus.Unliveable },
            new RoomCharge { Id = Guid.NewGuid(), RoomId = room.Id, Charge = 100, StartDate = today.AddDays(-10), EndDate = today.AddDays(-1) },
            new RoomCharge { Id = Guid.NewGuid(), RoomId = room.Id, Charge = 200, StartDate = today },
            new RoomCharge { Id = Guid.NewGuid(), RoomId = room.Id, Charge = 300, StartDate = today.AddDays(1) },
            new RoomCharge { Id = Guid.NewGuid(), RoomId = unavailable.Id, Charge = 150, StartDate = today });
        await context.SaveChangesAsync();
        using var queryContext = TestQueryContext.Create(context, databaseName);
        var repository = new RoomQueryRepository(Mock.Of<Serilog.ILogger>(), queryContext);
        var request = new GetFilteredRoomsForTenantRequestModel
        {
            FilterCriteria = [new FilterCriterion { FieldName = "isAvailable", Operator = FilterOperator.Equals, Values = ["true"] }]
        };

        // Act
        var result = await repository.FindFilteredRoomsForTenantAsync(request);

        // Assert
        result.TotalItems.Should().Be(1);
        var item = result.Items.Should().ContainSingle().Subject;
        item.Id.Should().Be(room.Id);
        item.Charge.Should().Be(200);
        item.DefaultImage!.Id.Should().Be(image.Id);
        item.LandlordInfo.FirstName.Should().Be("Lan");
        item.AddressLine.WardName.Should().Be("Ward");
    }
}
