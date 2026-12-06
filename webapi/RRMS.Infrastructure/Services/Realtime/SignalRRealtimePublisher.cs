using System.Diagnostics;
using Microsoft.AspNetCore.SignalR;
using RRMS.Application.Interfaces.Realtime;

namespace RRMS.Infrastructure.Services.Realtime;

public sealed class SignalRRealtimePublisher<THub> : IRealtimePublisher where THub : Hub
{
    private readonly IHubContext<THub> _hubContext;
    private readonly Serilog.ILogger _logger;

    public SignalRRealtimePublisher(IHubContext<THub> hubContext, Serilog.ILogger logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task PublishToUserAsync<T>(Guid userId, string eventName, T payload, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await _hubContext.Clients.User(userId.ToString("D")).SendAsync(eventName, payload, cancellationToken);
            _logger.Information("Realtime event {EventName} published for user {UserId} in {ElapsedMs} ms", eventName, userId, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception exception)
        {
            _logger.Warning(exception, "Realtime event {EventName} failed for user {UserId} after {ElapsedMs} ms", eventName, userId, stopwatch.ElapsedMilliseconds);
            throw;
        }
    }

    public Task PublishToUsersAsync<T>(IReadOnlyCollection<Guid> userIds, string eventName, T payload, CancellationToken cancellationToken = default)
    {
        return _hubContext
            .Clients
            .Users([.. userIds.Select(id => id.ToString("D"))])
            .SendAsync(eventName, payload, cancellationToken);
    }
}
