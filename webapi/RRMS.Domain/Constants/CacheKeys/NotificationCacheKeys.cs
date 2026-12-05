namespace RRMS.Domain.Constants.CacheKeys;

public static class NotificationCacheKeys
{
    private const string GetLatest = "rrms:notifications:latest:{userId}";

    public static CacheKeyObject GetLatestKey(string userId) => new()
    {
        Key = GetLatest.Replace("{userId}", userId),
        Expiration = CacheKeyObject.GetJitter(TimeSpan.FromDays(1), 300)
    };
}