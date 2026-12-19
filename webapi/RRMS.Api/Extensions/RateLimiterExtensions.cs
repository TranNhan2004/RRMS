using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;
using RRMS.Domain.Constants.CacheKeys;
using RRMS.Infrastructure.Options;
using RRMS.Infrastructure.Services.RateLimiter;
using StackExchange.Redis;

namespace RRMS.Api.Extensions;

public static class RateLimiterPolicies
{
    public const string Auth = "Auth";
    public const string Standard = "Standard";
    public const string Export = "Export";
}

public static class RateLimiterExtensions
{
    public static IServiceCollection AddApplicationRateLimiter(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRateLimiter(rateLimiterOptions =>
        {
            rateLimiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            rateLimiterOptions.AddPolicy(RateLimiterPolicies.Standard, context =>
            {
                var options = context.RequestServices.GetRequiredService<IOptions<RateLimiterOptions>>().Value.Standard;
                var identity = GetIdentityPartition(context);
                var key = RateLimitCacheKeys.GetKey(RateLimiterPolicies.Standard, identity.type, identity.id).Key;
                var redis = context.RequestServices.GetRequiredService<IConnectionMultiplexer>();
                return RateLimitPartition.Get(key, _ => new RedisTokenBucketRateLimiter(redis, key, options.TokenLimit, options.TokensPerPeriod, options.ReplenishmentPeriod));
            });
            rateLimiterOptions.AddPolicy(RateLimiterPolicies.Export, context =>
            {
                var options = context.RequestServices.GetRequiredService<IOptions<RateLimiterOptions>>().Value.Export;
                var identity = GetIdentityPartition(context);
                var key = RateLimitCacheKeys.GetKey(RateLimiterPolicies.Export, identity.type, identity.id).Key;
                var redis = context.RequestServices.GetRequiredService<IConnectionMultiplexer>();
                return RateLimitPartition.Get(key, _ => new RedisTokenBucketRateLimiter(redis, key, options.TokenLimit, options.TokensPerPeriod, options.ReplenishmentPeriod));
            });
            rateLimiterOptions.AddPolicy(RateLimiterPolicies.Auth, context =>
            {
                var options = context.RequestServices.GetRequiredService<IOptions<RateLimiterOptions>>().Value.Auth;
                var key = RateLimitCacheKeys.GetKey(RateLimiterPolicies.Auth, "ip", GetClientIpAddress(context)).Key;
                var redis = context.RequestServices.GetRequiredService<IConnectionMultiplexer>();
                return RateLimitPartition.Get(key, _ => new RedisTokenBucketRateLimiter(redis, key, options.TokenLimit, options.TokensPerPeriod, options.ReplenishmentPeriod));
            });
        });
        return services;
    }

    private static (string type, string id) GetIdentityPartition(HttpContext context)
    {
        var subject = context.User.Identities
            .Where(identity => identity.IsAuthenticated)
            .Select(identity => identity.FindFirst(ClaimTypes.NameIdentifier)?.Value)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
        return subject is null ? ("ip", GetClientIpAddress(context)) : ("user", subject);
    }

    private static string GetClientIpAddress(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
