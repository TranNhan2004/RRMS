using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using RRMS.Api.Extensions;
using RRMS.Application.Interfaces.Services.Authentication;
using RRMS.Domain.Constants.Authentication;
using RRMS.Infrastructure.Services.Authentication;

namespace RRMS.Api.Hubs;

[Authorize]
public sealed class RealtimeHub : Hub
{
    private readonly SessionCookieService _sessionCookieService;
    private readonly RedisTicketStore _redisTicketStore;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IHostEnvironment _environment;
    private readonly Serilog.ILogger _logger;
    private const string MonitorKey = "session-monitor";

    public RealtimeHub(
        SessionCookieService sessionCookieService,
        RedisTicketStore redisTicketStore,
        IServiceScopeFactory serviceScopeFactory,
        IHostEnvironment environment,
        Serilog.ILogger logger)
    {
        _sessionCookieService = sessionCookieService;
        _redisTicketStore = redisTicketStore;
        _serviceScopeFactory = serviceScopeFactory;
        _environment = environment;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        if (!_environment.IsDevelopment()
            || Context.User?.Identity?.AuthenticationType != DevelopmentAuthenticationHandler.SchemeName)
        {
            var httpContext = Context.GetHttpContext();
            var key = httpContext is null ? null : _sessionCookieService.ReadSessionKey(httpContext);
            if (key is null)
            {
                Context.Abort();
                return;
            }

            Context.Items[MonitorKey] = MonitorSessionAsync(key, Context);
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items.TryGetValue(MonitorKey, out var monitor) && monitor is Task task)
        {
            await task;
        }
        await base.OnDisconnectedAsync(exception);
    }

    private async Task MonitorSessionAsync(string key, HubCallerContext context)
    {
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
            while (await timer.WaitForNextTickAsync(context.ConnectionAborted))
            {
                var ticket = await _redisTicketStore.RetrieveAsync(key);
                var subject = ticket?.Principal.FindFirstValue(AuthenticationClaimTypes.Subject);
                var role = ticket?.Principal.FindFirstValue(ClaimTypes.Role);
                if (!Guid.TryParse(subject, out var userId) || string.IsNullOrEmpty(role))
                {
                    context.Abort();
                    return;
                }

                using var scope = _serviceScopeFactory.CreateScope();
                var dataService = scope.ServiceProvider.GetRequiredService<IAuthenticationDataService>();
                var roles = await dataService.FindEligibleRolesAsync(userId, context.ConnectionAborted);
                if (!roles.Contains(role, StringComparer.Ordinal))
                {
                    context.Abort();
                    return;
                }
            }
        }
        catch (OperationCanceledException) when (context.ConnectionAborted.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            _logger.Warning(exception, "Realtime session validation failed; closing connection");
            context.Abort();
        }
    }
}
