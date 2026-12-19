using AwesomeAssertions;
using RRMS.Infrastructure.Options;
using RRMS.Infrastructure.Services.Background;
using Xunit;

namespace RRMS.Infrastructure.Tests.Services.Background;

public class BackgroundQueueTests
{
    [Fact]
    public async Task EnqueueAsync_ShouldWaitAndHonorCancellation_WhenQueueIsFull()
    {
        // Arrange
        var queue = new BackgroundQueue<string>(Microsoft.Extensions.Options.Options.Create(new BackgroundOptions<string>
        {
            Capacity = 1
        }));
        await queue.EnqueueAsync("first");
        using var cancellation = new CancellationTokenSource();

        // Act
        var enqueue = queue.EnqueueAsync("second", cancellation.Token).AsTask();
        cancellation.Cancel();
        var action = async () => await enqueue;

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
        (await queue.DequeueAsync(CancellationToken.None)).Payload.Should().Be("first");
    }

    [Fact]
    public async Task TryRequeue_ShouldPreserveEnvelope_WhenRetryIsAccepted()
    {
        // Arrange
        var queue = new BackgroundQueue<string>(Microsoft.Extensions.Options.Options.Create(new BackgroundOptions<string>()));
        var beforeEnqueue = DateTimeOffset.UtcNow;
        var id = await queue.EnqueueAsync("payload");
        var afterEnqueue = DateTimeOffset.UtcNow;
        var original = await queue.DequeueAsync(CancellationToken.None);
        var retry = original with { RetryCount = 1 };

        // Act
        var accepted = queue.TryRequeue(retry);
        var result = await queue.DequeueAsync(CancellationToken.None);

        // Assert
        accepted.Should().BeTrue();
        result.Id.Should().Be(id);
        result.EnqueuedAtUtc.Should().Be(original.EnqueuedAtUtc);
        result.EnqueuedAtUtc.Should().BeOnOrAfter(beforeEnqueue).And.BeOnOrBefore(afterEnqueue);
        result.RetryCount.Should().Be(1);
        result.Payload.Should().Be("payload");
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(1, 10)]
    [InlineData(10, 20)]
    public void GetDelay_ShouldUseCappedBackoff_WhenJitterIsDisabled(int retryCount, int seconds)
    {
        // Arrange
        var options = new BackgroundOptions<string>
        {
            InitialRetryDelay = TimeSpan.FromSeconds(5),
            MaxRetryDelay = TimeSpan.FromSeconds(20),
            EnableJitter = false
        };

        // Act
        var delay = BackgroundRetryPolicy.GetDelay(options, retryCount);

        // Assert
        delay.Should().Be(TimeSpan.FromSeconds(seconds));
    }
}
