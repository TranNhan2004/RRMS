using RRMS.Infrastructure.Repositories.Users;
using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;
using Xunit;

namespace RRMS.Infrastructure.Tests.Repositories;

public class GenericCommandRepositoryTests
{
    [Fact]
    public async Task FindFirstByConditionAsync_ShouldTrackByDefault_WhenEntityExists()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new RRMSCommandDbContext(options);
        var repository = new UserCommandRepository(Mock.Of<Serilog.ILogger>(), context);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.org"
        };
        repository.Add(user);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        // Act
        var result = await repository.FindFirstByConditionAsync(value => value.Id == user.Id);

        // Assert
        result.Should().NotBeNull();
        context.Entry(result!).State.Should().Be(EntityState.Unchanged);
    }

    [Fact]
    public async Task FindFirstByConditionAsync_ShouldNotTrack_WhenTrackingIsDisabled()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new RRMSCommandDbContext(options);
        var repository = new UserCommandRepository(Mock.Of<Serilog.ILogger>(), context);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.org"
        };
        repository.Add(user);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        // Act
        var result = await repository.FindFirstByConditionAsync(value => value.Id == user.Id, trackChanges: false);

        // Assert
        result.Should().NotBeNull();
        context.Entry(result!).State.Should().Be(EntityState.Detached);
    }

    [Fact]
    public async Task FindAllAsync_ShouldIncludeDeletedWithoutTracking_WhenOptionsAreSet()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new RRMSCommandDbContext(options);
        var repository = new UserCommandRepository(Mock.Of<Serilog.ILogger>(), context);
        repository.Add(new User
        {
            Id = Guid.NewGuid(),
            Email = "deleted@example.org",
            DeletedAt = DateTimeOffset.UtcNow
        });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        // Act
        var result = await repository.FindAllAsync(trackChanges: false, ignoreQueryFilters: true);

        // Assert
        result.Should().ContainSingle();
        context.Entry(result[0]).State.Should().Be(EntityState.Detached);
    }

    [Fact]
    public async Task Remove_ShouldDeleteEntity_WhenChangesAreSaved()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new RRMSCommandDbContext(options);
        var repository = new UserCommandRepository(Mock.Of<Serilog.ILogger>(), context);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.org"
        };
        repository.Add(user);
        await context.SaveChangesAsync();

        // Act
        repository.Remove(user);
        await context.SaveChangesAsync();

        // Assert
        (await context.Users.FirstOrDefaultAsync(value => value.Id == user.Id)).Should().BeNull();
    }
}
