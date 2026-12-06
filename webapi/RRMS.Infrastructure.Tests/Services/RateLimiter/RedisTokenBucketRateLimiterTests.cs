using System.Threading.RateLimiting;
using AwesomeAssertions;
using Moq;
using RRMS.Infrastructure.Services.RateLimiter;
using StackExchange.Redis;
using Xunit;

namespace RRMS.Infrastructure.Tests.Services.RateLimiter;

public class RedisTokenBucketRateLimiterTests
{
    [Theory]
    [InlineData(1, 0, true)]
    [InlineData(0, 1500, false)]
    public async Task AcquireAsync_ShouldReturnRedisDecision_WhenBucketIsChecked(int allowed, int retryMilliseconds, bool expected)
    {
        // Arrange
        var database = new Mock<IDatabase>();
        database.Setup(value => value.ScriptEvaluateAsync(It.IsAny<string>(), It.IsAny<RedisKey[]>(), It.IsAny<RedisValue[]>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(RedisResult.Create(new RedisResult[]
            {
                RedisResult.Create((RedisValue)allowed),
                RedisResult.Create((RedisValue)retryMilliseconds)
            }));
        var redis = new Mock<IConnectionMultiplexer>();
        redis.Setup(value => value.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        using var limiter = new RedisTokenBucketRateLimiter(redis.Object, "rrms:rate-limit:standard:user:abc", 10, 2, TimeSpan.FromSeconds(60));

        // Act
        using var lease = await limiter.AcquireAsync(1);

        // Assert
        lease.IsAcquired.Should().Be(expected);
        lease.TryGetMetadata(MetadataName.RetryAfter, out var retry).Should().Be(!expected);
        if (!expected)
        {
            retry.Should().Be(TimeSpan.FromMilliseconds(retryMilliseconds));
        }
        database.Verify(value => value.ScriptEvaluateAsync(It.IsAny<string>(), It.Is<RedisKey[]>(keys => keys.Length == 1 && keys[0] == "rrms:rate-limit:standard:user:abc"), It.Is<RedisValue[]>(arguments => arguments.Length == 4 && arguments[0] == 10 && arguments[1] == 2 && arguments[2] == 60000 && arguments[3] == 1), It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task AcquireAsync_ShouldRejectRequest_WhenPermitCountExceedsCapacity()
    {
        // Arrange
        var database = new Mock<IDatabase>();
        var redis = new Mock<IConnectionMultiplexer>();
        redis.Setup(value => value.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        using var limiter = new RedisTokenBucketRateLimiter(redis.Object, "key", 1, 1, TimeSpan.FromMinutes(1));

        // Act
        using var lease = await limiter.AcquireAsync(2);

        // Assert
        lease.IsAcquired.Should().BeFalse();
        database.VerifyNoOtherCalls();
    }
}
