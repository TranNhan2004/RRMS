namespace RRMS.Domain.Constants.CacheKeys;

public static class FileStorageCacheKeys
{
    public static CacheKeyObject GetPresignedDownloadUrlKey(string fileId, TimeSpan? expiry = null) => new()
    {
        Key = $"rrms:file-storages:download:{fileId}",
        Expiration = expiry
    };

    public static CacheKeyObject GetPresignedViewUrlKey(string fileId, TimeSpan? expiry = null) => new()
    {
        Key = $"rrms:file-storages:view:{fileId}",
        Expiration = expiry
    };

}
