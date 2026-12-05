using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;
using RRMS.Infrastructure.Repositories;
using Xunit;

namespace RRMS.Infrastructure.Tests.Repositories;

public class NotificationRepositoryTests
{
    [Fact]
    public async Task FindAllAsync_ShouldExcludeDeletedNotifications_WhenNotificationsExist()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new AppDbContext(options);
        var repository = new NotificationRepository(new Mock<Serilog.ILogger>().Object, context);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "owner@example.com"
        };
        context.Users.Add(user);
        repository.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Title = "Active",
            Content = "A"
        });
        repository.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Title = "Active",
            Content = "Z"
        });
        repository.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Title = "Deleted",
            Content = "Content",
            DeletedAt = DateTimeOffset.UtcNow
        });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        // Act
        var result = await repository.FindAllAsync();
        var ordered = await repository.FindAllByConditionAsync(
            notification => notification.UserId == user.Id,
            include: [notification => notification.User],
            orderBy: [(notification => notification.Title, true), (notification => notification.Content, false)],
            limit: 1);
        var first = await repository.FindFirstByConditionAsync(
            notification => notification.UserId == user.Id && notification.Title == "Active",
            orderBy: [(notification => notification.Content, false)]);
        var hidden = await repository.FindFirstByConditionAsync(notification => notification.Title == "Deleted");
        var tracked = await repository.FindAllByConditionAsync(
            notification => notification.UserId == user.Id,
            trackChanges: true);
        var deleted = await repository.FindFirstByConditionAsync(
            notification => notification.Title == "Deleted",
            trackChanges: true,
            ignoreSoftDeletedQueryFilter: true);
        var allIncludingDeleted = await repository.FindAllByConditionAsync(ignoreSoftDeletedQueryFilter: true);
        var cancelled = () => repository.FindAllByConditionAsync(cancellationToken: cancellationSource.Token);
        var invalidLimit = () => repository.FindAllByConditionAsync(limit: 0);

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(notification => notification.Title == "Active");
        ordered.Should().ContainSingle();
        ordered[0].Content.Should().Be("Z");
        ordered[0].User.Email.Should().Be("owner@example.com");
        context.Entry(ordered[0]).State.Should().Be(EntityState.Detached);
        first!.Content.Should().Be("Z");
        context.Entry(first).State.Should().Be(EntityState.Detached);
        hidden.Should().BeNull();
        tracked.Should().HaveCount(2);
        tracked.Should().OnlyContain(notification => context.Entry(notification).State == EntityState.Unchanged);
        deleted.Should().NotBeNull();
        context.Entry(deleted!).State.Should().Be(EntityState.Unchanged);
        allIncludingDeleted.Should().HaveCount(3);
        await cancelled.Should().ThrowAsync<OperationCanceledException>();
        await invalidLimit.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Model_ShouldMapDatabaseObjects_WhenNotificationIsConfigured()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=test;Username=test")
            .Options;
        using var context = new AppDbContext(options);

        // Act
        var notification = context.Model.FindEntityType(typeof(Notification));

        // Assert
        notification.Should().NotBeNull();
        notification!.GetTableName().Should().Be("notifications");
        notification.FindProperty(nameof(Notification.Data))!.GetColumnType().Should().Be("jsonb");
        notification.GetIndexes().Should().Contain(index => index.Properties.Any(property => property.Name == nameof(Notification.UserId)));
        notification.GetIndexes().Should().Contain(index =>
            index.GetDatabaseName() == "idx_notifications_user_id_read_at" &&
            index.Properties.Select(property => property.Name).SequenceEqual(new[] { nameof(Notification.UserId), nameof(Notification.ReadAt) }));
    }
}
