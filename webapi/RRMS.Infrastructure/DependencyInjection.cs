using RRMS.Application.Interfaces.Repositories.AddressLines;
using RRMS.Application.Interfaces.Repositories.AuditLogs;
using RRMS.Application.Interfaces.Repositories.EmailTemplates;
using RRMS.Application.Interfaces.Repositories.FileStorages;
using RRMS.Application.Interfaces.Repositories.Notifications;
using RRMS.Application.Interfaces.Repositories.Provinces;
using RRMS.Application.Interfaces.Repositories.Roles;
using RRMS.Application.Interfaces.Repositories.RoomImages;
using RRMS.Application.Interfaces.Repositories.UserCredentials;
using RRMS.Application.Interfaces.Repositories.UserIdentities;
using RRMS.Application.Interfaces.Repositories.UserProfiles;
using RRMS.Application.Interfaces.Repositories.UserRoles;
using RRMS.Application.Interfaces.Repositories.Users;
using RRMS.Application.Interfaces.Repositories.Wards;
using RRMS.Infrastructure.Repositories.AddressLines;
using RRMS.Infrastructure.Repositories.AuditLogs;
using RRMS.Infrastructure.Repositories.EmailTemplates;
using RRMS.Infrastructure.Repositories.FileStorages;
using RRMS.Infrastructure.Repositories.Notifications;
using RRMS.Infrastructure.Repositories.Provinces;
using RRMS.Infrastructure.Repositories.Roles;
using RRMS.Infrastructure.Repositories.RoomImages;
using RRMS.Infrastructure.Repositories.UserCredentials;
using RRMS.Infrastructure.Repositories.UserIdentities;
using RRMS.Infrastructure.Repositories.UserProfiles;
using RRMS.Infrastructure.Repositories.UserRoles;
using RRMS.Infrastructure.Repositories.Users;
using RRMS.Infrastructure.Repositories.Wards;
using Amazon.Runtime;
using Amazon.S3;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using RRMS.Application.Interfaces.Contexts;
using RRMS.Application.Interfaces.Services.Authentication;
using RRMS.Infrastructure.Services.Authentication;
using RRMS.Infrastructure.Services.Email;
using RRMS.Application.Interfaces.Services.Email;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Application.Interfaces.Services.Cache;
using RRMS.Infrastructure.Contexts;
using RRMS.Infrastructure.Options;
using RRMS.Infrastructure.Persistence;
using RRMS.Infrastructure.Persistence.Interceptors;
using RRMS.Infrastructure.Services.Cache;
using RRMS.Infrastructure.Services.Audit;
using RRMS.Application.Interfaces.Services.ObjectStorages;
using RRMS.Infrastructure.Services.ObjectStorages;
using RRMS.Infrastructure.Services.ExportJobs;
using RRMS.Application.Interfaces.Services.Notifications;
using RRMS.Infrastructure.Services.Realtime;
using RRMS.Infrastructure.Services.Background;
using RRMS.Application.Interfaces.Services.Background;
using RRMS.Application.Models.Audit;
using RRMS.Application.Models.Email;
using RRMS.Application.Models.Exports;

using RRMS.Application.Interfaces.Repositories.Rentals;
using RRMS.Application.Interfaces.Repositories.RoomCharges;
using RRMS.Application.Interfaces.Repositories.RoomCodes;
using RRMS.Infrastructure.Repositories.Rentals;
using RRMS.Infrastructure.Repositories.RoomCharges;
using RRMS.Infrastructure.Repositories.RoomCodes;
using RRMS.Application.Interfaces.Repositories.Rooms;
using RRMS.Infrastructure.Repositories.Rooms;

namespace RRMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<RateLimiterOptions>()
            .BindConfiguration(RateLimiterOptions.SectionName)
            .Validate(x => x.Auth.TokenLimit > 0, "RateLimiter:Auth:TokenLimit must be positive.")
            .Validate(x => x.Auth.TokensPerPeriod > 0, "RateLimiter:Auth:TokensPerPeriod must be positive.")
            .Validate(x => x.Auth.QueueLimit == 0, "RateLimiter:Auth:QueueLimit must be zero; distributed queuing is not supported.")
            .Validate(x => x.Auth.ReplenishmentPeriod.TotalMilliseconds >= 1 && x.Auth.ReplenishmentPeriod.TotalMilliseconds <= int.MaxValue, "RateLimiter:Auth:ReplenishmentPeriod must be between one millisecond and 2147483647 milliseconds.")
            .Validate(x => x.Standard.TokenLimit > 0, "RateLimiter:Standard:TokenLimit must be positive.")
            .Validate(x => x.Standard.TokensPerPeriod > 0, "RateLimiter:Standard:TokensPerPeriod must be positive.")
            .Validate(x => x.Standard.QueueLimit == 0, "RateLimiter:Standard:QueueLimit must be zero; distributed queuing is not supported.")
            .Validate(x => x.Standard.ReplenishmentPeriod.TotalMilliseconds >= 1 && x.Standard.ReplenishmentPeriod.TotalMilliseconds <= int.MaxValue, "RateLimiter:Standard:ReplenishmentPeriod must be between one millisecond and 2147483647 milliseconds.")
            .Validate(x => x.Export.TokenLimit > 0, "RateLimiter:Export:TokenLimit must be positive.")
            .Validate(x => x.Export.TokensPerPeriod > 0, "RateLimiter:Export:TokensPerPeriod must be positive.")
            .Validate(x => x.Export.QueueLimit == 0, "RateLimiter:Export:QueueLimit must be zero; distributed queuing is not supported.")
            .Validate(x => x.Export.ReplenishmentPeriod.TotalMilliseconds >= 1 && x.Export.ReplenishmentPeriod.TotalMilliseconds <= int.MaxValue, "RateLimiter:Export:ReplenishmentPeriod must be between one millisecond and 2147483647 milliseconds.")
            .ValidateOnStart();

        services
            .AddOptions<EmailOptions>()
            .BindConfiguration(EmailOptions.SectionName)
            .Validate(options => !string.IsNullOrWhiteSpace(options.Host), "Email:Host is required.")
            .Validate(options => options.Port is >= 1 and <= 65535, "Email:Port must be between 1 and 65535.")
            .Validate(options => OptionsValidation.ValidEmailAddress(options.DefaultFromEmail), "Email:DefaultFromEmail must be a valid email address.")
            .Validate(options => OptionsValidation.MatchingCredentials(options.Username, options.Password), "Email:Username and Email:Password must both be provided or both omitted.")
            .ValidateOnStart();

        services
            .AddOptions<AuthOptions>()
            .BindConfiguration(AuthOptions.SectionName)
            .Validate(options => OptionsValidation.FrontendUrl(options.FrontendPath), "Auth:FrontendPath must be an HTTPS URL, or an HTTP URL on localhost.")
            .Validate<IHostEnvironment>((options, environment) => options.Credentials != null && OptionsValidation.VerificationUrl(options.Credentials.VerificationUrl, environment.IsDevelopment()), "Auth:Credentials:VerificationUrl must be HTTPS, except in the Development environment.")
            .Validate(options => options.Credentials != null && options.Credentials.RegistrationVerificationTtl > TimeSpan.Zero, "Auth:Credentials:RegistrationVerificationTtl must be positive.")
            .Validate(options => options.Credentials != null && options.Credentials.RegistrationCompletionTtl > TimeSpan.Zero, "Auth:Credentials:RegistrationCompletionTtl must be positive.")
            .Validate(options => options.Credentials != null && options.Credentials.RoleSelectionTtl > TimeSpan.Zero, "Auth:Credentials:RoleSelectionTtl must be positive.")
            .Validate(options => options.Session != null && options.Session.SlidingExpiration > TimeSpan.Zero, "Auth:Session:SlidingExpiration must be positive.")
            .Validate(options => options.Session != null && options.Session.AbsoluteExpiration > TimeSpan.Zero, "Auth:Session:AbsoluteExpiration must be positive.")
            .Validate(options => options.Session != null && options.Session.ExternalExpiration > TimeSpan.Zero, "Auth:Session:ExternalExpiration must be positive.")
            .Validate(options => options.Session != null && options.Session.SlidingExpiration <= options.Session.AbsoluteExpiration, "Auth:Session:SlidingExpiration must not exceed AbsoluteExpiration.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Session?.Cookie?.Name) && !options.Session.Cookie.Name.StartsWith("__Host-", StringComparison.Ordinal), "Auth:Session:Cookie:Name must be a non-prefixed cookie name.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.PendingSession?.Cookie?.Name) && !options.PendingSession.Cookie.Name.StartsWith("__Host-", StringComparison.Ordinal), "Auth:PendingSession:Cookie:Name must be a non-prefixed cookie name.")
            .Validate(options => options.Google != null && !string.IsNullOrWhiteSpace(options.Google.ClientId), "Auth:Google:ClientId is required.")
            .Validate(options => options.Google != null && !string.IsNullOrWhiteSpace(options.Google.ClientSecret), "Auth:Google:ClientSecret is required.")
            .ValidateOnStart();

        services
            .AddOptions<CsrfOptions>()
            .BindConfiguration(CsrfOptions.SectionName)
            .Validate(options => !string.IsNullOrWhiteSpace(options.HeaderName), "Csrf:HeaderName is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.CookieTokenName) && !options.CookieTokenName.StartsWith("__Host-", StringComparison.Ordinal), "Csrf:CookieTokenName must be a non-prefixed cookie name.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.RequestTokenCookieName), "Csrf:RequestTokenCookieName is required.")
            .ValidateOnStart();

        services
            .AddOptions<CorsOptions>()
            .BindConfiguration(CorsOptions.SectionName)
            .Validate(options => options.AllowedOrigins != null && options.AllowedOrigins.All(OptionsValidation.CorsOrigin), "Cors:AllowedOrigins must contain explicit HTTP or HTTPS origins.")
            .ValidateOnStart();

        services
            .AddOptions<ObjectStorageOptions>()
            .BindConfiguration(ObjectStorageOptions.SectionName)
            .Validate(options => Uri.TryCreate(options.Endpoint, UriKind.Absolute, out var endpoint)
                && (endpoint.Scheme == Uri.UriSchemeHttp || endpoint.Scheme == Uri.UriSchemeHttps),
                "ObjectStorage:Endpoint must be an absolute HTTP or HTTPS URL.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.BucketName), "ObjectStorage:BucketName is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Region), "ObjectStorage:Region is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.AccessKey), "ObjectStorage:AccessKey is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.SecretKey), "ObjectStorage:SecretKey is required.")
            .ValidateOnStart();

        services.AddOptions<BackgroundRetryOptions>()
            .Bind(configuration.GetSection("BackgroundTasks:RetryScheduler"))
            .Validate(options => options.Capacity > 0 && options.QueueFullRetryDelay > TimeSpan.Zero,
                "Invalid background retry scheduler configuration.")
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment hostEnvironment)
    {
        // Database
        var dbConnectionString = configuration.GetConnectionString("PostgreSQL")
            ?? throw new InvalidOperationException("Connection string of 'PostgreSQL' not found.");

        services.AddSingleton<AuditSaveChangesInterceptor>();

        services.AddDbContext<RRMSCommandDbContext>((sp, options) =>
        {
            var interceptor = sp.GetRequiredService<AuditSaveChangesInterceptor>();

            options
                .UseNpgsql(dbConnectionString)
                .AddInterceptors(interceptor);
        });

        services.AddDbContext<RRMSQueryDbContext>(options => options.UseNpgsql(dbConnectionString));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<RRMSCommandDbContext>());

        // Background Job
        services.AddSingleton<BackgroundRetryScheduler>();
        services.AddSingleton<IBackgroundRetryScheduler>(provider => provider.GetRequiredService<BackgroundRetryScheduler>());
        services.AddHostedService(provider => provider.GetRequiredService<BackgroundRetryScheduler>());
        services.AddBackgroundTask<AuditLogJob, AuditLogHandler>(configuration.GetSection("BackgroundTasks:Audit"));
        services.AddBackgroundTask<ExportJobModel, ExportBackgroundHandler>(configuration.GetSection("BackgroundTasks:Export"));
        services.AddBackgroundTask<EmailMessageModel, EmailBackgroundHandler>(configuration.GetSection("BackgroundTasks:Email"));

        var cacheConnectionString = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("Connection string of 'Redis' not found.");

        // SignalR 
        var signalRPrefix = $"rrms:{hostEnvironment.EnvironmentName.ToLowerInvariant()}:signalr";

        services
            .AddSignalR(options =>
            {
                options.KeepAliveInterval = TimeSpan.FromSeconds(15);
                options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
            })
            .AddStackExchangeRedis(cacheConnectionString, options =>
            {
                options.Configuration.ChannelPrefix = RedisChannel.Literal(signalRPrefix);
            });

        services.AddScoped<INotificationSenderService, NotificationSenderService>();

        // Cache service
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var options = ConfigurationOptions.Parse(cacheConnectionString);
            options.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(options);
        });

        services.AddSingleton<ICacheService, RedisService>();

        // Email
        services.AddSingleton<IEmailSenderService, SmtpEmailSender>();

        // Authentication
        services.AddSingleton<IPasswordService, Argon2PasswordService>();
        services.AddSingleton<IAuthenticationEmailService, AuthenticationEmailService>();
        services.AddScoped<IAuthenticationDataService, AuthenticationDataService>();
        services.AddScoped<IGoogleIdentityCommandService, GoogleIdentityCommandService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddScoped<ISessionManagementService, SessionManagementService>();
        services.AddScoped<AuthenticationSessionService>();
        services.AddScoped<AuthenticationEventLogger>();
        services.AddScoped<GoogleAuthenticationService>();
        services.AddSingleton<IAuthenticationChallengeStore, AuthenticationChallengeStore>();

        // Context
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserContext, CurrentUserContext>();
        services.AddSingleton<ICurrentRequestContext, CurrentRequestContext>();

        // Object storage
        services.AddSingleton<IAmazonS3>(sp =>
        {
            var storage = sp.GetRequiredService<IOptions<ObjectStorageOptions>>().Value;
            var credentials = new BasicAWSCredentials(storage.AccessKey, storage.SecretKey);
            var config = new AmazonS3Config
            {
                ServiceURL = storage.Endpoint,
                AuthenticationRegion = storage.Region,
                ForcePathStyle = storage.ForcePathStyle
            };
            return new AmazonS3Client(credentials, config);
        });
        services.AddSingleton<IObjectStorageService, RustFsObjectStorageService>();

        // Repositories
        services.AddScoped<IRentalQueryRepository, RentalQueryRepository>();
        services.AddScoped<IRentalCommandRepository, RentalCommandRepository>();
        services.AddScoped<IRoomQueryRepository, RoomQueryRepository>();
        services.AddScoped<IRoomCommandRepository, RoomCommandRepository>();
        services.AddScoped<IRoomChargeQueryRepository, RoomChargeQueryRepository>();
        services.AddScoped<IRoomChargeCommandRepository, RoomChargeCommandRepository>();
        services.AddScoped<IRoomCodeQueryRepository, RoomCodeQueryRepository>();
        services.AddScoped<IRoomCodeCommandRepository, RoomCodeCommandRepository>();
        services.AddScoped<IAddressLineQueryRepository, AddressLineQueryRepository>();
        services.AddScoped<IAddressLineCommandRepository, AddressLineCommandRepository>();
        services.AddScoped<IProvinceQueryRepository, ProvinceQueryRepository>();
        services.AddScoped<IProvinceCommandRepository, ProvinceCommandRepository>();
        services.AddScoped<IWardQueryRepository, WardQueryRepository>();
        services.AddScoped<IWardCommandRepository, WardCommandRepository>();
        services.AddScoped<IUserQueryRepository, UserQueryRepository>();
        services.AddScoped<IUserCommandRepository, UserCommandRepository>();
        services.AddScoped<IUserCredentialQueryRepository, UserCredentialQueryRepository>();
        services.AddScoped<IUserCredentialCommandRepository, UserCredentialCommandRepository>();
        services.AddScoped<IUserIdentityQueryRepository, UserIdentityQueryRepository>();
        services.AddScoped<IUserIdentityCommandRepository, UserIdentityCommandRepository>();
        services.AddScoped<IUserProfileQueryRepository, UserProfileQueryRepository>();
        services.AddScoped<IUserProfileCommandRepository, UserProfileCommandRepository>();
        services.AddScoped<IRoleQueryRepository, RoleQueryRepository>();
        services.AddScoped<IRoleCommandRepository, RoleCommandRepository>();
        services.AddScoped<IUserRoleQueryRepository, UserRoleQueryRepository>();
        services.AddScoped<IUserRoleCommandRepository, UserRoleCommandRepository>();
        services.AddScoped<IRoomImageQueryRepository, RoomImageQueryRepository>();
        services.AddScoped<IRoomImageCommandRepository, RoomImageCommandRepository>();
        services.AddScoped<IAuditLogQueryRepository, AuditLogQueryRepository>();
        services.AddScoped<IAuditLogCommandRepository, AuditLogCommandRepository>();
        services.AddScoped<IFileStorageQueryRepository, FileStorageQueryRepository>();
        services.AddScoped<IFileStorageCommandRepository, FileStorageCommandRepository>();
        services.AddScoped<INotificationQueryRepository, NotificationQueryRepository>();
        services.AddScoped<INotificationCommandRepository, NotificationCommandRepository>();
        services.AddScoped<IEmailTemplateQueryRepository, EmailTemplateQueryRepository>();
        services.AddScoped<IEmailTemplateCommandRepository, EmailTemplateCommandRepository>();

        return services;
    }
    private static IServiceCollection AddBackgroundTask<TJob, THandler>(
        this IServiceCollection services,
        IConfigurationSection configuration)
        where THandler : class, IBackgroundHandler<TJob>
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(BackgroundQueue<TJob>)))
        {
            throw new InvalidOperationException($"Background job type {typeof(TJob).Name} is already registered.");
        }

        services.AddOptions<BackgroundOptions<TJob>>()
            .Bind(configuration)
            .Validate(options => options.Capacity > 0
                && options.MaxConcurrency > 0
                && options.MaxRetries >= 0
                && options.InitialRetryDelay > TimeSpan.Zero
                && options.MaxRetryDelay >= options.InitialRetryDelay
                && double.IsFinite(options.BackoffMultiplier)
                && options.BackoffMultiplier >= 1,
                "Invalid background task configuration.")
            .ValidateOnStart();

        services.AddSingleton<BackgroundQueue<TJob>>();
        services.AddSingleton<IBackgroundQueue<TJob>>(provider => provider.GetRequiredService<BackgroundQueue<TJob>>());
        services.AddScoped<IBackgroundHandler<TJob>, THandler>();
        services.AddHostedService<BackgroundWorker<TJob>>();
        return services;
    }

}
