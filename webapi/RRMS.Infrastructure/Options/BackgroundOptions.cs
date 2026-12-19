namespace RRMS.Infrastructure.Options;

public sealed class BackgroundOptions<TJob>
{
    public int Capacity { get; set; } = 1000;
    public int MaxConcurrency { get; set; } = 1;
    public int MaxRetries { get; set; } = 3;
    public TimeSpan InitialRetryDelay { get; set; } = TimeSpan.FromSeconds(5);
    public TimeSpan MaxRetryDelay { get; set; } = TimeSpan.FromMinutes(5);
    public double BackoffMultiplier { get; set; } = 2;
    public bool EnableJitter { get; set; } = true;
}
