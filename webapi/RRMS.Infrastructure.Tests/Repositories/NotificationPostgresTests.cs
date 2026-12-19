using RRMS.Infrastructure.Repositories.Notifications;
using RRMS.Infrastructure.Tests.Persistence;
using System.Text.Json;
using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Npgsql;
using RRMS.Domain.Entities;
using RRMS.Domain.Exceptions;
using RRMS.Domain.Enums.Common;
using RRMS.Application.Models.Common;
using RRMS.Application.Models.Notifications;
using RRMS.Infrastructure.Persistence;
using Xunit;

namespace RRMS.Infrastructure.Tests.Repositories;

public class NotificationPostgresFactAttribute : FactAttribute
{
    public NotificationPostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("RRMS_TEST_NOTIFICATION_POSTGRES")))
        {
            Skip = "Set RRMS_TEST_NOTIFICATION_POSTGRES to run PostgreSQL notification tests.";
        }
    }
}

public class NotificationPostgresTests
{
    [NotificationPostgresFact]
    public async Task SaveChangesAsync_ShouldRollbackOrPersist_WhenTransactionIsRolledBackOrCommitted()
    {
        // Arrange
        await using var connection = new NpgsqlConnection(Environment.GetEnvironmentVariable("RRMS_TEST_NOTIFICATION_POSTGRES"));
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TEMP TABLE notifications (
                id uuid PRIMARY KEY, user_id uuid NOT NULL, title text NOT NULL, content text NOT NULL,
                data jsonb NULL, read_at timestamptz NULL,
                created_at timestamptz NOT NULL, created_by_id uuid NULL, updated_at timestamptz NULL,
                updated_by_id uuid NULL, deleted_at timestamptz NULL, deleted_by_id uuid NULL
            )
            """;
        await command.ExecuteNonQueryAsync();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>().UseNpgsql(connection).Options;
        await using var context = new RRMSCommandDbContext(options);
        var userId = Guid.NewGuid();
        var first = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "First",
            Content = "Content",
            CreatedAt = DateTimeOffset.UtcNow,
            Data = JsonDocument.Parse("[1,\"two\"]")
        };

        // Act
        await using (var transaction = await context.Database.BeginTransactionAsync())
        {
            context.Notifications.Add(first);
            await context.SaveChangesWithoutAuditAsync();
            await transaction.RollbackAsync();
        }
        context.ChangeTracker.Clear();
        var afterRollback = await context.Notifications.CountAsync();
        var second = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "Second",
            Content = "Content",
            CreatedAt = DateTimeOffset.UtcNow,
            Data = JsonDocument.Parse("[1,\"two\"]")
        };
        await using (var transaction = await context.Database.BeginTransactionAsync())
        {
            context.Notifications.Add(second);
            await context.SaveChangesWithoutAuditAsync();
            await transaction.CommitAsync();
        }
        context.ChangeTracker.Clear();
        var saved = await context.Notifications.AsNoTracking().FirstOrDefaultAsync();

        // Assert
        afterRollback.Should().Be(0);
        saved.Should().NotBeNull();
        saved!.Id.Should().Be(second.Id);
        saved.Data!.RootElement[1].GetString().Should().Be("two");
    }
    [NotificationPostgresFact]
    public async Task FindLatestForUserAsync_ShouldFilterOwnedRowsAndSupportBatchRead_WhenNotificationsExist()
    {
        // Arrange
        await using var connection = new NpgsqlConnection(Environment.GetEnvironmentVariable("RRMS_TEST_NOTIFICATION_POSTGRES"));
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TEMP TABLE notifications (
                id uuid PRIMARY KEY, user_id uuid NOT NULL, title text NOT NULL, content text NOT NULL,
                data jsonb NULL, read_at timestamptz NULL,
                created_at timestamptz NOT NULL, created_by_id uuid NULL, updated_at timestamptz NULL,
                updated_by_id uuid NULL, deleted_at timestamptz NULL, deleted_by_id uuid NULL
            )
            """;
        await command.ExecuteNonQueryAsync();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>().UseNpgsql(connection).Options;
        await using var context = new RRMSCommandDbContext(options);
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var unread = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "Recent",
            Content = "Content",
            CreatedAt = now,
            Data = JsonDocument.Parse("{\"room\":1}")
        };
        var alreadyRead = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "Read",
            Content = "Content",
            CreatedAt = now.AddDays(-1),
            ReadAt = now.AddDays(-1)
        };
        var old = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "Old",
            Content = "Content",
            CreatedAt = now.AddDays(-11)
        };
        var other = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = otherUserId,
            Title = "Other",
            Content = "Content",
            CreatedAt = now
        };
        var deleted = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "Deleted",
            Content = "Content",
            CreatedAt = now,
            DeletedAt = now
        };
        context.Notifications.AddRange(unread, alreadyRead, old, other, deleted);
        await context.SaveChangesWithoutAuditAsync();
        context.ChangeTracker.Clear();
        using var queryContext = TestQueryContext.Create(context);
        var repository = new NotificationQueryRepository(new Mock<Serilog.ILogger>().Object, queryContext);
        var filter = new GetAllNotificationsRequestModel
        {
            CurrentPage = 1,
            ItemsPerPage = 10,
            FilterCriteria =
            [
                new FilterCriterion
                {
                    FieldName = "isRead",
                    Operator = FilterOperator.Equals,
                    Values = ["false"]
                }
            ]
        };

        // Act
        var latest = await repository.FindLatestForUserAsync(userId, true, now.AddDays(-10));
        var filtered = await repository.FindAllForUserAsync(userId, filter);
        var ordered = await repository.FindAllByConditionAsync(
            item => item.UserId == userId,
            orderBy: [(item => item.CreatedAt, false), (item => item.Title, true)],
            limit: 2);
        var includingDeleted = await repository.FindAllByConditionAsync(
            item => item.UserId == userId,
            ignoreQueryFilters: true);

        // Assert
        latest.Should().ContainSingle();
        latest[0].Id.Should().Be(unread.Id);
        latest[0].Data!.RootElement.GetProperty("room").GetInt32().Should().Be(1);
        filtered.TotalItems.Should().Be(2);
        filtered.Items.Select(item => item.Id).Should().Equal(unread.Id, old.Id);
        ordered.Select(item => item.Id).Should().Equal(unread.Id, alreadyRead.Id);
        includingDeleted.Should().HaveCount(4);
    }
    [NotificationPostgresFact]
    public async Task ReadFlagMigration_ShouldCreateCompositeIndex_WhenLegacyFlagIsRemoved()
    {
        // Arrange
        await using var connection = new NpgsqlConnection(Environment.GetEnvironmentVariable("RRMS_TEST_NOTIFICATION_POSTGRES"));
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TEMP TABLE notifications (
                id uuid PRIMARY KEY, user_id uuid NOT NULL, is_read boolean NOT NULL,
                read_at timestamptz NULL, updated_at timestamptz NULL,
                created_at timestamptz NOT NULL, deleted_at timestamptz NULL
            );
            CREATE INDEX idx_notifications_user_unread ON notifications (user_id)
                WHERE is_read = FALSE AND deleted_at IS NULL;
            INSERT INTO notifications (id, user_id, is_read, read_at, updated_at, created_at)
            VALUES
                ('00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000011', TRUE, NULL, '2026-01-02T00:00:00Z', '2026-01-01T00:00:00Z'),
                ('00000000-0000-0000-0000-000000000002', '00000000-0000-0000-0000-000000000011', TRUE, NULL, NULL, '2026-01-01T00:00:00Z'),
                ('00000000-0000-0000-0000-000000000003', '00000000-0000-0000-0000-000000000011', FALSE, NULL, NULL, '2026-01-01T00:00:00Z'),
                ('00000000-0000-0000-0000-000000000004', '00000000-0000-0000-0000-000000000011', FALSE, '2026-01-03T00:00:00Z', NULL, '2026-01-01T00:00:00Z');
            """;
        await command.ExecuteNonQueryAsync();
        var scriptPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
            "../../../../RRMS.Infrastructure/Persistence/SQL/DDL/v0.01/009.REPLACE_NOTIFICATION_READ_FLAG.sql"));
        var script = await File.ReadAllTextAsync(scriptPath);

        // Act
        command.CommandText = script;
        await command.ExecuteNonQueryAsync();
        command.CommandText = "SELECT read_at FROM notifications ORDER BY id";
        var timestamps = new List<DateTimeOffset?>();
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                timestamps.Add(reader.IsDBNull(0) ? null : reader.GetFieldValue<DateTimeOffset>(0));
            }
        }
        command.CommandText = "SELECT pg_get_indexdef(to_regclass('idx_notifications_user_id_read_at'))";
        var indexDefinition = (string?)await command.ExecuteScalarAsync();

        // Assert
        timestamps.Should().Equal(
            null,
            null,
            null,
            DateTimeOffset.Parse("2026-01-03T00:00:00Z"));
        indexDefinition.Should().Contain("(user_id, read_at)");
    }
    [NotificationPostgresFact]
    public async Task SaveChangesAsync_ShouldRejectStaleRead_WhenAnotherRequestAlreadyMarkedItRead()
    {
        // Arrange
        await using var connection = new NpgsqlConnection(Environment.GetEnvironmentVariable("RRMS_TEST_NOTIFICATION_POSTGRES"));
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TEMP TABLE notifications (
                id uuid PRIMARY KEY, user_id uuid NOT NULL, title text NOT NULL, content text NOT NULL,
                data jsonb NULL, read_at timestamptz NULL,
                created_at timestamptz NOT NULL, created_by_id uuid NULL, updated_at timestamptz NULL,
                updated_by_id uuid NULL, deleted_at timestamptz NULL, deleted_by_id uuid NULL
            )
            """;
        await command.ExecuteNonQueryAsync();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>().UseNpgsql(connection).Options;
        await using var firstContext = new RRMSCommandDbContext(options);
        await using var secondContext = new RRMSCommandDbContext(options);
        var userId = Guid.NewGuid();
        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = "Title",
            Content = "Content",
            CreatedAt = DateTimeOffset.UtcNow
        };
        firstContext.Notifications.Add(notification);
        await firstContext.SaveChangesWithoutAuditAsync();
        firstContext.ChangeTracker.Clear();
        var first = await firstContext.Notifications.FirstOrDefaultAsync();
        var second = await secondContext.Notifications.FirstOrDefaultAsync();
        var originalReadAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        first!.ReadAt = originalReadAt;
        second!.ReadAt = DateTimeOffset.UtcNow;

        // Act
        await firstContext.SaveChangesAsync(userId.ToString());
        var action = () => secondContext.SaveChangesAsync(userId.ToString());

        // Assert
        await action.Should().ThrowAsync<ConflictException>();
        secondContext.ChangeTracker.Clear();
        var saved = await secondContext.Notifications.AsNoTracking().FirstOrDefaultAsync();
        saved!.ReadAt.Should().BeCloseTo(originalReadAt, TimeSpan.FromMilliseconds(1));
    }
}
