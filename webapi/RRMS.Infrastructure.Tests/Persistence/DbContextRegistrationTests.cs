using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Application.Interfaces.Repositories.RoomImages;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;
using Xunit;

namespace RRMS.Infrastructure.Tests.Persistence;

public class DbContextRegistrationTests
{
    [Fact]
    public void AddInfrastructure_ShouldShareConnectionAndCommandUnitOfWork_WhenResolvingContexts()
    {
        // Arrange
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:PostgreSQL"] = "Host=localhost;Database=test;Username=test;Password=test",
            ["ConnectionStrings:Redis"] = "localhost:6379"
        }).Build();
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton<Serilog.ILogger>(Serilog.Log.Logger);
        services.AddInfrastructure(configuration, Mock.Of<IHostEnvironment>(environment => environment.EnvironmentName == "Development"));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        // Act
        var query = scope.ServiceProvider.GetRequiredService<RRMSQueryDbContext>();
        var command = scope.ServiceProvider.GetRequiredService<RRMSCommandDbContext>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var roomImageQueryRepository = scope.ServiceProvider.GetRequiredService<IRoomImageQueryRepository>();
        var roomImageCommandRepository = scope.ServiceProvider.GetRequiredService<IRoomImageCommandRepository>();

        // Assert
        query.Database.GetConnectionString().Should().Be(command.Database.GetConnectionString());
        query.ChangeTracker.QueryTrackingBehavior.Should().Be(QueryTrackingBehavior.NoTracking);
        command.ChangeTracker.QueryTrackingBehavior.Should().Be(QueryTrackingBehavior.TrackAll);
        unitOfWork.Should().BeSameAs(command);
        roomImageQueryRepository.Should().NotBeNull();
        roomImageCommandRepository.Should().NotBeNull();
    }
    [Fact]
    public void AddInfrastructure_ShouldRegisterQueryAndCommandRepositories_WhenEntityIsPersistable()
    {
        // Arrange
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:PostgreSQL"] = "Host=localhost;Database=test;Username=test;Password=test",
            ["ConnectionStrings:Redis"] = "localhost:6379"
        }).Build();
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton<Serilog.ILogger>(Serilog.Log.Logger);
        services.AddInfrastructure(configuration, Mock.Of<IHostEnvironment>(environment => environment.EnvironmentName == "Development"));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var entityTypes = typeof(AuditableEntity).Assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && type != typeof(AuditableEntity)
                && typeof(AuditableEntity).IsAssignableFrom(type));
        var repositoryAssembly = typeof(IGenericQueryRepository<>).Assembly;

        // Act
        var registrations = entityTypes.SelectMany(entityType => new[]
        {
            repositoryAssembly.GetTypes().SingleOrDefault(type => type.IsInterface && type.Name == $"I{entityType.Name}QueryRepository"),
            repositoryAssembly.GetTypes().SingleOrDefault(type => type.IsInterface && type.Name == $"I{entityType.Name}CommandRepository")
        }).ToList();

        // Assert
        registrations.Should().NotContainNulls();
        foreach (var repositoryType in registrations)
        {
            scope.ServiceProvider.GetService(repositoryType!).Should().NotBeNull($"{repositoryType!.Name} should be registered");
        }
    }
}
