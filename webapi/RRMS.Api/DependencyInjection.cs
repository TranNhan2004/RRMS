using RRMS.Api.Hubs;
using RRMS.Application.Interfaces.Realtime;
using RRMS.Infrastructure.Services.Realtime;

namespace RRMS.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IRealtimePublisher, SignalRRealtimePublisher<RealtimeHub>>();
        return services;
    }
}