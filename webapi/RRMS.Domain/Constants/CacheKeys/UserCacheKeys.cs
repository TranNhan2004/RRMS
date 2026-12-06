namespace RRMS.Domain.Constants.CacheKeys;

public static class UserCacheKeys
{
    public static CacheKeyObject GetCurrentUserKey(string id) => new()
    {
        Key = $"rrms:users:current:{id}",
        Expiration = CacheKeyObject.GetJitter(TimeSpan.FromMinutes(30), 300)
    };

    public static CacheKeyObject LocalBypassUserKey(string email, string activeRoleCode) => new()
    {
        Key = $"rrms:users:localbypass:rolecode:{email}:{activeRoleCode}",
        Expiration = CacheKeyObject.GetJitter(TimeSpan.FromHours(12), 300)
    };
}
