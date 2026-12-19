namespace RRMS.Infrastructure.Options;

public sealed class BackgroundRetryOptions
{
    public int Capacity { get; set; } = 10000;
    public TimeSpan QueueFullRetryDelay { get; set; } = TimeSpan.FromMilliseconds(250);
}
