using System.Diagnostics;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RRMS.Application.Exceptions.Background;
using RRMS.Application.Interfaces.Services.Background;
using RRMS.Application.Models.Background;
using RRMS.Infrastructure.Options;

namespace RRMS.Infrastructure.Services.Background;

internal sealed class BackgroundWorker<TJob> : BackgroundService
{
    private readonly BackgroundQueue<TJob> _queue;
    private readonly BackgroundOptions<TJob> _options;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IBackgroundRetryScheduler _scheduler;
    private readonly Serilog.ILogger _logger;
    private readonly IHostApplicationLifetime? _applicationLifetime;

    public BackgroundWorker(
        BackgroundQueue<TJob> queue,
        IOptions<BackgroundOptions<TJob>> options,
        IServiceScopeFactory scopeFactory,
        IBackgroundRetryScheduler scheduler,
        Serilog.ILogger logger,
        IHostApplicationLifetime? applicationLifetime = null)
    {
        _queue = queue;
        _options = options.Value;
        _scopeFactory = scopeFactory;
        _scheduler = scheduler;
        _logger = logger;
        _applicationLifetime = applicationLifetime;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var consumers = Enumerable.Range(0, _options.MaxConcurrency).Select(_ => ConsumeAsync(cancellation.Token)).ToArray();
        try
        {
            var finished = await Task.WhenAny(consumers);
            await finished;
        }
        finally
        {
            await cancellation.CancelAsync();
            await Task.WhenAll(consumers);
        }
    }

    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var job = await _queue.DequeueAsync(stoppingToken);
                var jobLogger = _logger
                    .ForContext("JobId", job.Id)
                    .ForContext("JobType", typeof(TJob).Name)
                    .ForContext("RetryCount", job.RetryCount)
                    .ForContext("Attempt", job.RetryCount + 1);

                var stopwatch = Stopwatch.StartNew();
                var tag = new KeyValuePair<string, object?>("job.type", typeof(TJob).Name);
                BackgroundMetrics.Active.Add(1, tag);
                Exception? failure = null;
                var succeeded = false;
                var scope = _scopeFactory.CreateAsyncScope();

                try
                {
                    var handler = scope.ServiceProvider.GetRequiredService<IBackgroundHandler<TJob>>();
                    try
                    {
                        await handler.HandleAsync(job.Payload, stoppingToken);
                        succeeded = true;
                    }
                    catch (Exception exception)
                    {
                        failure = exception;
                    }
                }
                finally
                {
                    BackgroundMetrics.Active.Add(-1, tag);
                    BackgroundMetrics.Duration.Record(stopwatch.Elapsed.TotalMilliseconds, tag);
                    try
                    {
                        await scope.DisposeAsync();
                    }
                    catch (Exception exception) when (succeeded || failure is not null)
                    {
                        jobLogger.Error(exception, "Background attempt scope disposal failed");
                    }
                }

                if (stoppingToken.IsCancellationRequested || _applicationLifetime?.ApplicationStopping.IsCancellationRequested == true)
                {
                    break;
                }

                if (succeeded)
                {
                    jobLogger.Information("Background job completed in {DurationMs} ms", stopwatch.ElapsedMilliseconds);
                    continue;
                }

                var reason = failure is NonRetryableBackgroundException
                    ? BackgroundFailureReason.NonRetryable
                    : BackgroundFailureReason.RetryLimitReached;

                if (reason != BackgroundFailureReason.NonRetryable && job.RetryCount < _options.MaxRetries)
                {
                    var delay = BackgroundRetryPolicy.GetDelay(_options, job.RetryCount);
                    if (_scheduler.TrySchedule(job with { RetryCount = job.RetryCount + 1 }, delay))
                    {
                        BackgroundMetrics.Retries.Add(1, tag);
                        jobLogger.Warning(failure, "Background job retry scheduled in {DelayMs} ms", delay.TotalMilliseconds);
                        continue;
                    }

                    if (stoppingToken.IsCancellationRequested || _applicationLifetime?.ApplicationStopping.IsCancellationRequested == true)
                    {
                        break;
                    }

                    BackgroundMetrics.RetryRejected.Add(1, tag);
                    reason = BackgroundFailureReason.RetrySchedulerRejected;
                }

                BackgroundMetrics.Failed.Add(1, tag);
                jobLogger.Error(failure, "Background job permanently failed: {Reason}", reason);
                try
                {
                    await using var failureScope = _scopeFactory.CreateAsyncScope();
                    var handler = failureScope.ServiceProvider.GetRequiredService<IBackgroundHandler<TJob>>();
                    await handler.OnFailedAsync(
                        job.Payload,
                        new BackgroundFailure(job.Id, job.RetryCount, reason, failure!),
                        stoppingToken);
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    BackgroundMetrics.CallbackFailed.Add(1, tag);
                    jobLogger.Error(exception, "Background failure callback failed");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (ChannelClosedException)
        {
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _queue.Complete();
        _logger.Information(
            "Background queue {JobType} stopped accepting work with {ReadyCount} queued jobs",
            typeof(TJob).Name,
            _queue.Count);
        return base.StopAsync(cancellationToken);
    }
}
