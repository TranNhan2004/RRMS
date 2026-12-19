using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RRMS.Application.Interfaces.Services.Background;
using RRMS.Application.Models.Background;
using RRMS.Infrastructure.Options;

namespace RRMS.Infrastructure.Services.Background;

internal sealed class BackgroundRetryScheduler : BackgroundService, IBackgroundRetryScheduler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly BackgroundRetryOptions _options;
    private readonly Serilog.ILogger _logger;
    private readonly Lock _lock = new();
    private readonly PriorityQueue<ScheduledRetryJob, (DateTimeOffset DueAt, long Sequence)> _pending = new();
    private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
    {
        FullMode = BoundedChannelFullMode.DropWrite
    });
    private long _sequence;
    private int _outstanding;
    private bool _accepting = true;

    public BackgroundRetryScheduler(
        IServiceProvider serviceProvider,
        IOptions<BackgroundRetryOptions> options,
        Serilog.ILogger logger)
    {
        _serviceProvider = serviceProvider;
        _options = options.Value;
        _logger = logger;
    }

    public bool TrySchedule<TJob>(BackgroundJob<TJob> job, TimeSpan delay)
    {
        var queue = _serviceProvider.GetRequiredService<BackgroundQueue<TJob>>();
        var entry = new ScheduledRetryJob(job.Id, typeof(TJob), () => queue.TryRequeue(job), () => queue.IsCompleted);
        lock (_lock)
        {
            if (!_accepting || _outstanding >= _options.Capacity)
            {
                return false;
            }

            _outstanding++;
            BackgroundMetrics.Outstanding.Add(1);
            _pending.Enqueue(entry, (DateTimeOffset.UtcNow + delay, _sequence++));
        }

        _wake.Writer.TryWrite(true);
        return true;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ScheduledRetryJob? entry = null;
                TimeSpan? delay = null;
                lock (_lock)
                {
                    if (_pending.TryPeek(out _, out var priority))
                    {
                        delay = priority.DueAt - DateTimeOffset.UtcNow;
                        if (delay <= TimeSpan.Zero)
                        {
                            entry = _pending.Dequeue();
                        }
                    }
                }

                if (entry is not null)
                {
                    if (entry.TryDispatch())
                    {
                        BackgroundMetrics.Requeued.Add(1, new KeyValuePair<string, object?>("job.type", entry.JobType.Name));
                        lock (_lock)
                        {
                            _outstanding--;
                            BackgroundMetrics.Outstanding.Add(-1);
                        }
                    }
                    else if (entry.IsClosed())
                    {
                        throw new InvalidOperationException("A background queue closed while the retry scheduler was running.");
                    }
                    else
                    {
                        lock (_lock)
                        {
                            _pending.Enqueue(entry, (DateTimeOffset.UtcNow + _options.QueueFullRetryDelay, _sequence++));
                        }
                    }

                    continue;
                }

                if (delay is null)
                {
                    await _wake.Reader.ReadAsync(stoppingToken);
                }
                else
                {
                    using var waitCancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                    var signal = _wake.Reader.ReadAsync(waitCancellation.Token).AsTask();
                    var timer = Task.Delay(delay.Value, waitCancellation.Token);
                    await Task.WhenAny(signal, timer);
                    await waitCancellation.CancelAsync();
                    try
                    {
                        await Task.WhenAll(signal, timer);
                    }
                    catch (OperationCanceledException) when (waitCancellation.IsCancellationRequested)
                    {
                    }
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            int abandoned;
            lock (_lock)
            {
                _accepting = false;
                abandoned = _outstanding;
                _pending.Clear();
                _outstanding = 0;
            }

            BackgroundMetrics.Outstanding.Add(-abandoned);
            _logger.Information("Background retry scheduler stopped with {OutstandingCount} abandoned retries", abandoned);
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _accepting = false;
        }

        return base.StopAsync(cancellationToken);
    }
}
