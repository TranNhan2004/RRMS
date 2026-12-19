using RRMS.Infrastructure.Options;

namespace RRMS.Infrastructure.Services.Background;

internal static class BackgroundRetryPolicy
{
    internal static TimeSpan GetDelay<TJob>(BackgroundOptions<TJob> options, int retryCount)
    {
        var milliseconds = Math.Min(options.MaxRetryDelay.TotalMilliseconds,
            options.InitialRetryDelay.TotalMilliseconds * Math.Pow(options.BackoffMultiplier, retryCount));
        if (options.EnableJitter)
        {
            milliseconds *= 0.5 + Random.Shared.NextDouble() * 0.5;
        }

        return TimeSpan.FromMilliseconds(milliseconds);
    }
}
