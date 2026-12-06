namespace RRMS.Infrastructure.Options;

public sealed class RateLimiterOptions
{
    public const string SectionName = "RateLimiter";

    public AuthRateLimiterOptions Auth { get; init; } = new();
    public StandardRateLimiterOptions Standard { get; init; } = new();
    public ExportRateLimiterOptions Export { get; set; } = new();
}

public sealed class AuthRateLimiterOptions
{
    public int TokenLimit { get; init; }
    public int TokensPerPeriod { get; init; }
    public TimeSpan ReplenishmentPeriod { get; init; }
    public int QueueLimit { get; init; }
}

public sealed class StandardRateLimiterOptions
{
    public int TokenLimit { get; init; }
    public int TokensPerPeriod { get; init; }
    public TimeSpan ReplenishmentPeriod { get; init; }
    public int QueueLimit { get; init; }
}


public sealed class ExportRateLimiterOptions
{
    public int TokenLimit { get; init; }
    public int TokensPerPeriod { get; init; }
    public TimeSpan ReplenishmentPeriod { get; init; }
    public int QueueLimit { get; init; }
}