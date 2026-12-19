using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using RRMS.Application.Exceptions.Background;
using RRMS.Application.Interfaces.Services.Background;
using RRMS.Application.Models.Background;
using RRMS.Infrastructure.Options;
using RRMS.Infrastructure.Services.Background;
using Xunit;

namespace RRMS.Infrastructure.Tests.Services.Background;

public class BackgroundWorkerTests
{
    [Fact]
    public async Task Worker_ShouldCallFailureHandler_WhenFailureIsNonRetryable()
    {
        // Arrange
        var options = Microsoft.Extensions.Options.Options.Create(new BackgroundOptions<string>());
        var queue = new BackgroundQueue<string>(options);
        var scheduler = new Mock<IBackgroundRetryScheduler>();
        var completion = new TaskCompletionSource<BackgroundFailure>(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new Mock<IBackgroundHandler<string>>();
        handler.Setup(value => value.HandleAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NonRetryableBackgroundException("invalid"));
        handler.Setup(value => value.OnFailedAsync(It.IsAny<string>(), It.IsAny<BackgroundFailure>(), It.IsAny<CancellationToken>()))
            .Callback<string, BackgroundFailure, CancellationToken>((_, failure, _) => completion.TrySetResult(failure))
            .Returns(Task.CompletedTask);
        using var provider = new ServiceCollection().AddScoped(_ => handler.Object).BuildServiceProvider();
        using var worker = new BackgroundWorker<string>(queue, options, provider.GetRequiredService<IServiceScopeFactory>(),
            scheduler.Object, Serilog.Log.Logger);
        await worker.StartAsync(CancellationToken.None);

        // Act
        var id = await queue.EnqueueAsync("job");
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);

        // Assert
        result.JobId.Should().Be(id);
        result.Reason.Should().Be(BackgroundFailureReason.NonRetryable);
        scheduler.Verify(value => value.TrySchedule(It.IsAny<BackgroundJob<string>>(), It.IsAny<TimeSpan>()), Times.Never);
    }

    [Fact]
    public async Task Worker_ShouldScheduleRetry_WhenHandlerFails()
    {
        // Arrange
        var options = Microsoft.Extensions.Options.Options.Create(new BackgroundOptions<string>
        {
            EnableJitter = false
        });
        var queue = new BackgroundQueue<string>(options);
        var scheduled = new TaskCompletionSource<BackgroundJob<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var scheduler = new Mock<IBackgroundRetryScheduler>();
        scheduler.Setup(value => value.TrySchedule(It.IsAny<BackgroundJob<string>>(), It.IsAny<TimeSpan>()))
            .Callback<BackgroundJob<string>, TimeSpan>((job, _) => scheduled.TrySetResult(job)).Returns(true);
        var handler = new Mock<IBackgroundHandler<string>>();
        handler.Setup(value => value.HandleAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());
        using var provider = new ServiceCollection().AddScoped(_ => handler.Object).BuildServiceProvider();
        using var worker = new BackgroundWorker<string>(queue, options, provider.GetRequiredService<IServiceScopeFactory>(),
            scheduler.Object, Serilog.Log.Logger);
        await worker.StartAsync(CancellationToken.None);

        // Act
        var id = await queue.EnqueueAsync("job");
        var retry = await scheduled.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);

        // Assert
        retry.Id.Should().Be(id);
        retry.RetryCount.Should().Be(1);
        handler.Verify(value => value.OnFailedAsync(It.IsAny<string>(), It.IsAny<BackgroundFailure>(), It.IsAny<CancellationToken>()), Times.Never);
    }
    [Fact]
    public async Task Worker_ShouldIncludeJobContext_WhenJobCompletes()
    {
        // Arrange
        var options = Microsoft.Extensions.Options.Options.Create(new BackgroundOptions<string>());
        var queue = new BackgroundQueue<string>(options);
        var completion = new TaskCompletionSource<Serilog.Events.LogEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var sink = new Mock<Serilog.Core.ILogEventSink>();
        sink.Setup(value => value.Emit(It.IsAny<Serilog.Events.LogEvent>()))
            .Callback<Serilog.Events.LogEvent>(value => completion.TrySetResult(value));
        using var logger = new Serilog.LoggerConfiguration().WriteTo.Sink(sink.Object).CreateLogger();
        var handler = new Mock<IBackgroundHandler<string>>();
        handler.Setup(value => value.HandleAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        using var provider = new ServiceCollection().AddScoped(_ => handler.Object).BuildServiceProvider();
        using var worker = new BackgroundWorker<string>(queue, options, provider.GetRequiredService<IServiceScopeFactory>(),
            Mock.Of<IBackgroundRetryScheduler>(), logger);
        await worker.StartAsync(CancellationToken.None);

        // Act
        var id = await queue.EnqueueAsync("job");
        var logEvent = await completion.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);

        // Assert
        logEvent.Properties["JobId"].Should().Be(new Serilog.Events.ScalarValue(id));
        logEvent.Properties["JobType"].Should().Be(new Serilog.Events.ScalarValue("String"));
        logEvent.Properties["RetryCount"].Should().Be(new Serilog.Events.ScalarValue(0));
        logEvent.Properties["Attempt"].Should().Be(new Serilog.Events.ScalarValue(1));
    }

}
