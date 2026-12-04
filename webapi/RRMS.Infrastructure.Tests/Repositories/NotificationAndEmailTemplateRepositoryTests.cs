using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;
using RRMS.Infrastructure.Repositories;
using Xunit;

namespace RRMS.Infrastructure.Tests.Repositories;

public class NotificationAndEmailTemplateRepositoryTests
{
    [Fact]
    public async Task FindAllAsync_ShouldExcludeDeletedNotifications_WhenNotificationsExist()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new NotificationRepository(new Mock<Serilog.ILogger>().Object, context);
        repository.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Title = "Active",
            Content = "Content"
        });
        repository.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Title = "Deleted",
            Content = "Content",
            DeletedAt = DateTimeOffset.UtcNow
        });
        await context.SaveChangesAsync();

        // Act
        var result = await repository.FindAllAsync();

        // Assert
        result.Should().ContainSingle();
        result[0].Title.Should().Be("Active");
    }

    [Fact]
    public async Task FindAllAsync_ShouldExcludeDeletedTemplates_WhenTemplatesExist()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new EmailTemplateRepository(new Mock<Serilog.ILogger>().Object, context);
        repository.Add(new EmailTemplate
        {
            Id = Guid.NewGuid(),
            TemplateKey = "active",
            SubjectTemplate = "Subject",
            BodyTemplate = "Body"
        });
        repository.Add(new EmailTemplate
        {
            Id = Guid.NewGuid(),
            TemplateKey = "deleted",
            SubjectTemplate = "Subject",
            BodyTemplate = "Body",
            DeletedAt = DateTimeOffset.UtcNow
        });
        await context.SaveChangesAsync();

        // Act
        var result = await repository.FindAllAsync();

        // Assert
        result.Should().ContainSingle();
        result[0].TemplateKey.Should().Be("active");
    }

    [Fact]
    public void Model_ShouldMapDatabaseObjects_WhenEntitiesAreConfigured()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=test;Username=test")
            .Options;
        using var context = new AppDbContext(options);

        // Act
        var notification = context.Model.FindEntityType(typeof(Notification));
        var template = context.Model.FindEntityType(typeof(EmailTemplate));

        // Assert
        notification.Should().NotBeNull();
        notification!.GetTableName().Should().Be("notifications");
        notification.FindProperty(nameof(Notification.Data))!.GetColumnType().Should().Be("jsonb");
        notification.GetIndexes().Should().Contain(index => index.Properties.Any(property => property.Name == nameof(Notification.UserId)));
        template.Should().NotBeNull();
        template!.GetTableName().Should().Be("email_templates");
        template.GetIndexes().Should().Contain(index => index.IsUnique && index.Properties.Any(property => property.Name == nameof(EmailTemplate.TemplateKey)));
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }
}
