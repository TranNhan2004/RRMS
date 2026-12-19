namespace RRMS.Infrastructure.Services.Background;

internal sealed record ScheduledRetryJob(
    Guid JobId,
    Type JobType,
    Func<bool> TryDispatch,
    Func<bool> IsClosed);
