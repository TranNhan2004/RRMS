using AwesomeAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Moq;
using RRMS.Application.Interfaces.Services.Background;
using RRMS.Application.Models.Email;
using RRMS.Infrastructure.Options;
using RRMS.Infrastructure.Services.Background;
using Xunit;

namespace RRMS.Infrastructure.Tests.Services.Background;

public class BackgroundRegistrationTests
{
    [Fact]
    public void AddInfrastructure_ShouldShareSingletons_WhenResolvingBackgroundServices()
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

        // Act
        var queue = provider.GetRequiredService<IBackgroundQueue<EmailMessageModel>>();
        var scheduler = provider.GetRequiredService<IBackgroundRetryScheduler>();
        var hosted = provider.GetServices<IHostedService>().ToList();

        // Assert
        queue.Should().BeSameAs(provider.GetRequiredService<BackgroundQueue<EmailMessageModel>>());
        scheduler.Should().BeSameAs(provider.GetRequiredService<BackgroundRetryScheduler>());
        hosted.Count(service => ReferenceEquals(service, scheduler)).Should().Be(1);
    }

    [Theory]
    [InlineData("BackgroundTasks:Email:Capacity", "0")]
    [InlineData("BackgroundTasks:Email:MaxConcurrency", "0")]
    [InlineData("BackgroundTasks:Email:MaxRetries", "-1")]
    [InlineData("BackgroundTasks:Email:BackoffMultiplier", "0.5")]
    public void AddInfrastructure_ShouldRejectInvalidOptions_WhenConfigurationIsInvalid(string key, string value)
    {
        // Arrange
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:PostgreSQL"] = "Host=localhost;Database=test;Username=test;Password=test",
            ["ConnectionStrings:Redis"] = "localhost:6379",
            [key] = value
        }).Build();
        var services = new ServiceCollection();
        services.AddInfrastructure(configuration, Mock.Of<IHostEnvironment>(environment => environment.EnvironmentName == "Development"));
        using var provider = services.BuildServiceProvider();

        // Act
        var action = () => provider.GetRequiredService<IOptions<BackgroundOptions<EmailMessageModel>>>().Value;

        // Assert
        action.Should().Throw<OptionsValidationException>();
    }
}
