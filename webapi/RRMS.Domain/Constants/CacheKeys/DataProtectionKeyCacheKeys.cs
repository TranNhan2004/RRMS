namespace RRMS.Domain.Constants.CacheKeys;

public static class DataProtectionKeyCacheKeys
{
    public static CacheKeyObject GetDpkRingKey() => new()
    {
        Key = "rrms:data-protection-keys"
    };
}
