using AwesomeAssertions;
using RRMS.Api.Tests.Authentication;
using RRMS.Infrastructure.Services.RateLimiter;
using StackExchange.Redis;

namespace RRMS.Api.Tests.Extensions;

public class RedisTokenBucketIntegrationTests
{
    [RedisFact]
    public async Task AcquireAsync_ShouldShareCapacityAcrossInstances_WhenRequestsRace()
    {
        // Arrange
        using var redis = await ConnectionMultiplexer.ConnectAsync(Environment.GetEnvironmentVariable("RRMS_TEST_REDIS")!);
        var key = $"rrms:rate-limit:standard:user:{Guid.NewGuid()}";
        using var first = new RedisTokenBucketRateLimiter(redis, key, 3, 1, TimeSpan.FromMinutes(1));
        using var second = new RedisTokenBucketRateLimiter(redis, key, 3, 1, TimeSpan.FromMinutes(1));

        try
        {
            // Act
            var leases = await Task.WhenAll(Enumerable.Range(0, 20).Select(index =>
                (index % 2 == 0 ? first : second).AcquireAsync().AsTask()));

            // Assert
            leases.Count(lease => lease.IsAcquired).Should().Be(3);
            (await redis.GetDatabase().KeyTimeToLiveAsync(key)).Should().NotBeNull();
            foreach (var lease in leases)
            {
                lease.Dispose();
            }
        }
        finally
        {
            await redis.GetDatabase().KeyDeleteAsync(key);
        }
    }

    [RedisFact]
    public async Task AcquireAsync_ShouldReplenishBucket_WhenTimePasses()
    {
        // Arrange
        using var redis = await ConnectionMultiplexer.ConnectAsync(Environment.GetEnvironmentVariable("RRMS_TEST_REDIS")!);
        var key = $"rrms:rate-limit:standard:ip:{Guid.NewGuid()}";
        using var limiter = new RedisTokenBucketRateLimiter(redis, key, 3, 1, TimeSpan.FromMinutes(1));

        try
        {
            using var first = await limiter.AcquireAsync(3);
            using var denied = await limiter.AcquireAsync();
            var database = redis.GetDatabase();
            var timestamp = (long)await database.HashGetAsync(key, "timestamp");
            await database.HashSetAsync(key, "timestamp", timestamp - 61000);

            // Act
            using var replenished = await limiter.AcquireAsync();
            using var deniedAgain = await limiter.AcquireAsync();
            var ttl = await database.KeyTimeToLiveAsync(key);

            // Assert
            first.IsAcquired.Should().BeTrue();
            denied.IsAcquired.Should().BeFalse();
            replenished.IsAcquired.Should().BeTrue();
            deniedAgain.IsAcquired.Should().BeFalse();
            ttl.Should().BeGreaterThan(TimeSpan.FromMinutes(2));
        }
        finally
        {
            await redis.GetDatabase().KeyDeleteAsync(key);
        }
    }
}
