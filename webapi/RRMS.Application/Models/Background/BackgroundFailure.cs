namespace RRMS.Application.Models.Background;

public enum BackgroundFailureReason
{
    NonRetryable,
    RetryLimitReached,
    RetrySchedulerRejected
}

public sealed record BackgroundFailure(
    Guid JobId,
    int RetryCount,
    BackgroundFailureReason Reason,
    Exception Exception);
