using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using RRMS.Application.Models.Background;
using RRMS.Infrastructure.Options;
using RRMS.Infrastructure.Services.Background;
using Xunit;

namespace RRMS.Infrastructure.Tests.Services.Background;

public class BackgroundRetrySchedulerTests
{
    [Fact]
    public async Task TrySchedule_ShouldDispatchOtherTypes_WhenOneQueueIsFull()
    {
        // Arrange
        var first = new BackgroundQueue<string>(Microsoft.Extensions.Options.Options.Create(new BackgroundOptions<string> { Capacity = 1 }));
        var second = new BackgroundQueue<int>(Microsoft.Extensions.Options.Options.Create(new BackgroundOptions<int> { Capacity = 1 }));
        await first.EnqueueAsync("occupied");
        using var provider = new ServiceCollection().AddSingleton(first).AddSingleton(second).BuildServiceProvider();
        var logger = new Mock<Serilog.ILogger>();
        using var scheduler = new BackgroundRetryScheduler(provider,
            Microsoft.Extensions.Options.Options.Create(new BackgroundRetryOptions
            {
                Capacity = 2,
                QueueFullRetryDelay = TimeSpan.FromMilliseconds(20)
            }), logger.Object);
        await scheduler.StartAsync(CancellationToken.None);
        var now = DateTimeOffset.UtcNow;
        var blocked = new BackgroundJob<string>(Guid.NewGuid(), "retry", 1, now);
        var ready = new BackgroundJob<int>(Guid.NewGuid(), 42, 1, now);

        // Act
        var acceptedFirst = scheduler.TrySchedule(blocked, TimeSpan.Zero);
        var acceptedSecond = scheduler.TrySchedule(ready, TimeSpan.Zero);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var dispatched = await second.DequeueAsync(timeout.Token);
        await first.DequeueAsync(timeout.Token);
        var retried = await first.DequeueAsync(timeout.Token);
        await scheduler.StopAsync(CancellationToken.None);

        // Assert
        acceptedFirst.Should().BeTrue();
        acceptedSecond.Should().BeTrue();
        dispatched.Should().Be(ready);
        retried.Should().Be(blocked);
        logger.Verify(value => value.Information("Background retry scheduler stopped with {OutstandingCount} abandoned retries", 0), Times.Once);
    }

    [Fact]
    public async Task TrySchedule_ShouldReject_WhenSchedulerCapacityIsExhausted()
    {
        // Arrange
        var queue = new BackgroundQueue<string>(Microsoft.Extensions.Options.Options.Create(new BackgroundOptions<string>()));
        using var provider = new ServiceCollection().AddSingleton(queue).BuildServiceProvider();
        using var scheduler = new BackgroundRetryScheduler(provider,
            Microsoft.Extensions.Options.Options.Create(new BackgroundRetryOptions { Capacity = 1 }),
            Serilog.Log.Logger);
        var job = new BackgroundJob<string>(Guid.NewGuid(), "job", 1, DateTimeOffset.UtcNow);

        // Act
        var first = scheduler.TrySchedule(job, TimeSpan.FromMinutes(1));
        var second = scheduler.TrySchedule(job, TimeSpan.FromMinutes(1));
        await scheduler.StopAsync(CancellationToken.None);

        // Assert
        first.Should().BeTrue();
        second.Should().BeFalse();
    }
}
