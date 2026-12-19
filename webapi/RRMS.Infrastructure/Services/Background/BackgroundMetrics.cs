using System.Diagnostics.Metrics;

namespace RRMS.Infrastructure.Services.Background;

internal static class BackgroundMetrics
{
    private static readonly Meter Meter = new("RRMS.Background");
    internal static readonly Counter<long> Enqueued = Meter.CreateCounter<long>("background.enqueue");
    internal static readonly Counter<long> Rejected = Meter.CreateCounter<long>("background.enqueue.rejected");
    internal static readonly UpDownCounter<long> Ready = Meter.CreateUpDownCounter<long>("background.ready");
    internal static readonly UpDownCounter<long> Active = Meter.CreateUpDownCounter<long>("background.active");
    internal static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("background.duration", "ms");
    internal static readonly Counter<long> Retries = Meter.CreateCounter<long>("background.retry.scheduled");
    internal static readonly Counter<long> RetryRejected = Meter.CreateCounter<long>("background.retry.rejected");
    internal static readonly Counter<long> Requeued = Meter.CreateCounter<long>("background.retry.requeued");
    internal static readonly UpDownCounter<long> Outstanding = Meter.CreateUpDownCounter<long>("background.retry.outstanding");
    internal static readonly Counter<long> Failed = Meter.CreateCounter<long>("background.failed");
    internal static readonly Counter<long> CallbackFailed = Meter.CreateCounter<long>("background.callback.failed");
}
