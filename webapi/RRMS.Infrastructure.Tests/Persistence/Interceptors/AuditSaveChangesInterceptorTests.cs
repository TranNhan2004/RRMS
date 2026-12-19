using AwesomeAssertions;
using Moq;
using RRMS.Application.Interfaces.Contexts;
using RRMS.Application.Interfaces.Services.Background;
using RRMS.Application.Models.Audit;
using RRMS.Domain.Enums.Common;
using RRMS.Domain.Enums.Users;
using RRMS.Infrastructure.Persistence;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence.Interceptors;
using Xunit;

namespace RRMS.Infrastructure.Tests.Persistence.Interceptors;

public class AuditSaveChangesInterceptorTests
{
    [Fact]
    public async Task SavingChangesAsync_ShouldPreserveCreationTime_WhenNotificationIsStaged()
    {
        // Arrange
        var interceptor = new AuditSaveChangesInterceptor(Mock.Of<ICurrentRequestContext>(), Mock.Of<IBackgroundQueue<AuditLogJob>>());
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptor)
            .Options;
        await using var context = new RRMSCommandDbContext(options);
        var createdAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Title = "Title",
            Content = "Content",
            CreatedAt = createdAt
        };
        context.Notifications.Add(notification);

        // Act
        await context.SaveChangesAsync(Guid.NewGuid().ToString());

        // Assert
        notification.CreatedAt.Should().Be(createdAt);
    }

    [Fact]
    public void SerializeValues_ShouldOmitSensitiveFields_WhenPropertyIsMarkedAuditIgnore()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AuditTestContext>()
            .UseNpgsql("Host=localhost;Database=tests;Username=test;Password=test")
            .Options;
        using var context = new AuditTestContext(options);
        var credential = new AuditTestEntity
        {
            Id = Guid.NewGuid(),
            Name = "visible",
            PasswordHash = "secret"
        };
        var entry = context.Entry<BaseEntity>(credential);
        entry.State = EntityState.Added;

        // Act
        var json = AuditSaveChangesInterceptor.SerializeValues(entry, false);

        // Assert
        json.Should().Contain("visible");
        json.Should().NotContain("PasswordHash").And.NotContain("secret");
        using var document = JsonDocument.Parse(json!);
        document.RootElement.GetProperty("Name").GetString().Should().Be("visible");
    }

    [Fact]
    public async Task SavingChangesAsync_ShouldRecordDelete_WhenDeletedAtChangesFromNull()
    {
        // Arrange
        var queue = new Mock<IBackgroundQueue<AuditLogJob>>();
        IReadOnlyCollection<AuditLog>? logs = null;
        queue.Setup(x => x.EnqueueAsync(It.IsAny<AuditLogJob>(), It.IsAny<CancellationToken>()))
            .Callback<AuditLogJob, CancellationToken>((value, _) => logs = JsonSerializer.Deserialize<List<AuditLog>>(value.SerializedLogs))
            .ReturnsAsync(Guid.NewGuid());
        var interceptor = new AuditSaveChangesInterceptor(Mock.Of<ICurrentRequestContext>(), queue.Object);
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptor)
            .Options;
        await using var context = new RRMSCommandDbContext(options);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.com",
            Status = UserStatus.Active
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        user.DeletedAt = DateTimeOffset.UtcNow;
        var actorId = Guid.NewGuid();

        // Act
        await context.SaveChangesAsync(actorId.ToString());
        context.ChangeTracker.Clear();
        var savedUser = await context.Users.IgnoreQueryFilters().FirstOrDefaultAsync();

        // Assert
        savedUser.Should().NotBeNull();
        savedUser!.DeletedById.Should().Be(actorId);
        logs.Should().ContainSingle();
        var log = logs!.Single();
        log.Action.Should().Be(AuditAction.Delete);
        log.OldValues.Should().Contain("user@example.com");
        log.NewValues.Should().BeNull();
    }

    [Fact]
    public async Task SavingChangesAsync_ShouldRecordUpdate_WhenAlreadyDeletedEntityChanges()
    {
        // Arrange
        var queue = new Mock<IBackgroundQueue<AuditLogJob>>();
        IReadOnlyCollection<AuditLog>? logs = null;
        queue.Setup(x => x.EnqueueAsync(It.IsAny<AuditLogJob>(), It.IsAny<CancellationToken>()))
            .Callback<AuditLogJob, CancellationToken>((value, _) => logs = JsonSerializer.Deserialize<List<AuditLog>>(value.SerializedLogs))
            .ReturnsAsync(Guid.NewGuid());
        var interceptor = new AuditSaveChangesInterceptor(Mock.Of<ICurrentRequestContext>(), queue.Object);
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptor)
            .Options;
        await using var context = new RRMSCommandDbContext(options);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "old@example.com",
            DeletedAt = DateTimeOffset.UtcNow
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        user.Email = "new@example.com";

        // Act
        await context.SaveChangesAsync(Guid.NewGuid().ToString());

        // Assert
        logs.Should().ContainSingle();
        logs!.Single().Action.Should().Be(AuditAction.Update);
        logs.Single().NewValues.Should().Contain("new@example.com");
    }

    [Fact]
    public async Task SavingChangesAsync_ShouldClearDeletedById_WhenEntityIsRestored()
    {
        // Arrange
        var interceptor = new AuditSaveChangesInterceptor(Mock.Of<ICurrentRequestContext>(), Mock.Of<IBackgroundQueue<AuditLogJob>>());
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptor)
            .Options;
        await using var context = new RRMSCommandDbContext(options);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.com",
            DeletedAt = DateTimeOffset.UtcNow,
            DeletedById = Guid.NewGuid()
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        user.DeletedAt = null;

        // Act
        await context.SaveChangesAsync("system");
        context.ChangeTracker.Clear();
        var savedUser = await context.Users.FirstOrDefaultAsync();

        // Assert
        savedUser.Should().NotBeNull();
        savedUser!.DeletedById.Should().BeNull();
    }

    [Fact]
    public async Task SavingChangesAsync_ShouldLeaveDeletedByIdNull_WhenActorIsNotAUserId()
    {
        // Arrange
        var interceptor = new AuditSaveChangesInterceptor(Mock.Of<ICurrentRequestContext>(), Mock.Of<IBackgroundQueue<AuditLogJob>>());
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptor)
            .Options;
        await using var context = new RRMSCommandDbContext(options);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.com",
            Status = UserStatus.Active
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        user.DeletedAt = DateTimeOffset.UtcNow;

        // Act
        await context.SaveChangesAsync("system");
        context.ChangeTracker.Clear();
        var savedUser = await context.Users.IgnoreQueryFilters().FirstOrDefaultAsync();

        // Assert
        savedUser.Should().NotBeNull();
        savedUser!.DeletedById.Should().BeNull();
    }

    private sealed class AuditTestContext : DbContext
    {
        public AuditTestContext(DbContextOptions<AuditTestContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AuditTestEntity>().HasKey(x => x.Id);
            modelBuilder.Entity<AuditTestEntity>().Property(x => x.PasswordHash)
                .HasAnnotation(AuditSaveChangesInterceptor.AuditIgnoreAnnotation, true);
        }
    }

    private sealed class AuditTestEntity : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
    }
}
