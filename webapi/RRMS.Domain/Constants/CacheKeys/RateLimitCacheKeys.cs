namespace RRMS.Domain.Constants.CacheKeys;

public static class RateLimitCacheKeys
{
    public static CacheKeyObject GetKey(string policy, string controllerType, string idOrIp) => new()
    {
        Key = $"rrms:rate-limit:{policy.ToLowerInvariant()}:{controllerType}:{idOrIp}"
    };
}
