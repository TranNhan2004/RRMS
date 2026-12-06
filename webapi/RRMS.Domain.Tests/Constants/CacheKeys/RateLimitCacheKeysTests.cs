using AwesomeAssertions;
using RRMS.Domain.Constants.CacheKeys;
using Xunit;

namespace RRMS.Domain.Tests.Constants.CacheKeys;

public class RateLimitCacheKeysTests
{
    [Fact]
    public void GetKey_ShouldUsePolicyAndIdentity_WhenUserIsProvided()
    {
        // Arrange
        const string policy = "Standard";

        // Act
        var key = RateLimitCacheKeys.GetKey(policy, "user", "abc");

        // Assert
        key.Key.Should().Be("rrms:rate-limit:standard:user:abc");
        key.Expiration.Should().BeNull();
    }
}
