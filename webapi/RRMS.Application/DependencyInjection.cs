using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using RRMS.Application.Interfaces.Services.FileStorages;
using RRMS.Application.Services.FileStorages;

namespace RRMS.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<RRMS.Application.Interfaces.Services.Addresses.IAddressQueryService, RRMS.Application.Services.Addresses.AddressQueryService>();
        services.AddScoped<RRMS.Application.Interfaces.Services.Users.IUserCommandService, RRMS.Application.Services.Users.UserCommandService>();
        services.AddScoped<RRMS.Application.Interfaces.Services.Users.IUserQueryService, RRMS.Application.Services.Users.UserQueryService>();

        services.AddScoped<RRMS.Application.Interfaces.Services.Notifications.INotificationQueryService, RRMS.Application.Services.Notifications.NotificationQueryService>();
        services.AddScoped<RRMS.Application.Interfaces.Services.Notifications.INotificationCommandService, RRMS.Application.Services.Notifications.NotificationCommandService>();

        services.AddScoped<IFileStorageCommandService, FileStorageCommandService>();
        services.AddScoped<IFileStorageQueryService, FileStorageQueryService>();


        return services;
    }
}
