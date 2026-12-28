using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using RRMS.Application.Interfaces.Services.FileStorages;
using RRMS.Application.Services.FileStorages;
using RRMS.Application.Interfaces.Services.Addresses;
using RRMS.Application.Services.Addresses;
using RRMS.Application.Interfaces.Services.Users;
using RRMS.Application.Services.Users;
using RRMS.Application.Interfaces.Services.Notifications;
using RRMS.Application.Services.Notifications;

using RRMS.Application.Interfaces.Services.Rooms;
using RRMS.Application.Services.Rooms;

namespace RRMS.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<IAddressQueryService, AddressQueryService>();
        services.AddScoped<IRoomQueryService, RoomQueryService>();

        services.AddScoped<IUserCommandService, UserCommandService>();
        services.AddScoped<IUserQueryService, UserQueryService>();

        services.AddScoped<INotificationQueryService, NotificationQueryService>();
        services.AddScoped<INotificationCommandService, NotificationCommandService>();

        services.AddScoped<IFileStorageCommandService, FileStorageCommandService>();
        services.AddScoped<IFileStorageQueryService, FileStorageQueryService>();

        return services;
    }
}
