namespace RRMS.Application.Models.Background;

public sealed record BackgroundJob<TJob>(
    Guid Id,
    TJob Payload,
    int RetryCount,
    DateTimeOffset EnqueuedAtUtc);
