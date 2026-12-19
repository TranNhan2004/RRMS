using RRMS.Infrastructure.Repositories.EmailTemplates;
using RRMS.Infrastructure.Tests.Persistence;
using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;
using Xunit;

namespace RRMS.Infrastructure.Tests.Repositories;

public class EmailTemplateRepositoryTests
{
    [Fact]
    public async Task FindAllAsync_ShouldExcludeDeletedTemplates_WhenTemplatesExist()
    {
        // Arrange
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        await using var context = new RRMSCommandDbContext(options);
        using var queryContext = TestQueryContext.Create(context, databaseName);
        var repository = new EmailTemplateQueryRepository(new Mock<Serilog.ILogger>().Object, queryContext);
        context.EmailTemplates.Add(new EmailTemplate
        {
            Id = Guid.NewGuid(),
            TemplateKey = "active",
            SubjectTemplate = "Subject",
            BodyTemplate = "Body"
        });
        context.EmailTemplates.Add(new EmailTemplate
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
    public void Model_ShouldMapDatabaseObjects_WhenEmailTemplateIsConfigured()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseNpgsql("Host=localhost;Database=test;Username=test")
            .Options;
        using var context = new RRMSCommandDbContext(options);

        // Act
        var template = context.Model.FindEntityType(typeof(EmailTemplate));

        // Assert
        template.Should().NotBeNull();
        template!.GetTableName().Should().Be("email_templates");
        template.GetIndexes().Should().Contain(index => index.IsUnique && index.Properties.Any(property => property.Name == nameof(EmailTemplate.TemplateKey)));
    }
}
