namespace RRMS.Domain.Constants.CacheKeys;

public static class NotificationCacheKeys
{
    public static CacheKeyObject GetLatestKey(string userId) => new()
    {
        Key = $"rrms:notifications:latest:{userId}",
        Expiration = CacheKeyObject.GetJitter(TimeSpan.FromDays(1), 300)
    };
}