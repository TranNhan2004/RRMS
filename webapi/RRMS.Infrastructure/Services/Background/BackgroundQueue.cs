using System.Threading.Channels;
using Microsoft.Extensions.Options;
using RRMS.Application.Interfaces.Services.Background;
using RRMS.Application.Models.Background;
using RRMS.Infrastructure.Options;

namespace RRMS.Infrastructure.Services.Background;

internal sealed class BackgroundQueue<TJob> : IBackgroundQueue<TJob>
{
    private readonly Channel<BackgroundJob<TJob>> _channel;
    private int _closed;

    public BackgroundQueue(IOptions<BackgroundOptions<TJob>> options)
    {
        _channel = Channel.CreateBounded<BackgroundJob<TJob>>(new BoundedChannelOptions(options.Value.Capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
    }

    public async ValueTask<Guid> EnqueueAsync(TJob payload, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(payload);
        var job = new BackgroundJob<TJob>(Guid.CreateVersion7(), payload, 0, DateTimeOffset.UtcNow);
        try
        {
            await _channel.Writer.WriteAsync(job, cancellationToken);
            BackgroundMetrics.Enqueued.Add(1, new KeyValuePair<string, object?>("job.type", typeof(TJob).Name));
            BackgroundMetrics.Ready.Add(1, new KeyValuePair<string, object?>("job.type", typeof(TJob).Name));
            return job.Id;
        }
        catch
        {
            BackgroundMetrics.Rejected.Add(1, new KeyValuePair<string, object?>("job.type", typeof(TJob).Name));
            throw;
        }
    }

    internal async ValueTask<BackgroundJob<TJob>> DequeueAsync(CancellationToken cancellationToken)
    {
        var job = await _channel.Reader.ReadAsync(cancellationToken);
        BackgroundMetrics.Ready.Add(-1, new KeyValuePair<string, object?>("job.type", typeof(TJob).Name));
        return job;
    }

    internal bool TryRequeue(BackgroundJob<TJob> job)
    {
        if (!_channel.Writer.TryWrite(job))
        {
            return false;
        }

        BackgroundMetrics.Ready.Add(1, new KeyValuePair<string, object?>("job.type", typeof(TJob).Name));
        return true;
    }

    internal int Count => _channel.Reader.Count;

    internal bool IsCompleted => Volatile.Read(ref _closed) != 0;

    internal void Complete()
    {
        Interlocked.Exchange(ref _closed, 1);
        _channel.Writer.TryComplete();
    }
}
