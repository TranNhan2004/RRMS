namespace RRMS.Domain.Constants.CacheKeys;

public static class UserCacheKeys
{
    private const string GetCurrentUser = "rrms:users:current:{id}";
    private const string LocalBypassUser = "rrms:users:localbypass:rolecode:{email}:{activeRoleCode}";

    public static CacheKeyObject GetCurrentUserKey(string id) => new()
    {
        Key = GetCurrentUser.Replace("{id}", id),
        Expiration = CacheKeyObject.GetJitter(TimeSpan.FromMinutes(30), 300)
    };

    public static CacheKeyObject LocalBypassUserKey(string email, string activeRoleCode) => new()
    {
        Key = LocalBypassUser.Replace("{email}", email).Replace("{activeRoleCode}", activeRoleCode),
        Expiration = CacheKeyObject.GetJitter(TimeSpan.FromHours(12), 300)
    };
}
