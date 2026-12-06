using System.Diagnostics;
using System.Threading.RateLimiting;
using StackExchange.Redis;

namespace RRMS.Infrastructure.Services.RateLimiter;

/// <summary>Uses Redis server time and an atomic script to share a periodically refilled bucket.</summary>
public sealed class RedisTokenBucketRateLimiter : System.Threading.RateLimiting.RateLimiter
{
    private const string Script = """
        local capacity = tonumber(ARGV[1])
        local replenishment = tonumber(ARGV[2])
        local period = tonumber(ARGV[3])
        local requested = tonumber(ARGV[4])
        local time = redis.call('TIME')
        local now = time[1] * 1000 + math.floor(time[2] / 1000)
        local bucket = redis.call('HMGET', KEYS[1], 'tokens', 'timestamp')
        local tokens = math.min(capacity, tonumber(bucket[1]) or capacity)
        local last = tonumber(bucket[2]) or now
        local periods = math.floor(math.max(0, now - last) / period)
        if periods > 0 then
            tokens = math.min(capacity, tokens + periods * replenishment)
            last = last + periods * period
        end
        if tokens == capacity then
            last = math.max(now, last)
        end
        local accepted = 0
        local retry = 0
        if tokens >= requested then
            tokens = tokens - requested
            accepted = 1
        else
            retry = math.ceil((requested - tokens) / replenishment) * period - math.max(0, now - last)
        end
        redis.call('HSET', KEYS[1], 'tokens', tostring(tokens), 'timestamp', tostring(last))
        redis.call('PEXPIRE', KEYS[1], math.ceil(capacity / replenishment) * period)
        return { accepted, retry }
        """;
    private readonly IDatabase _database;
    private readonly string _key;
    private readonly int _capacity;
    private readonly int _tokensPerPeriod;
    private readonly long _periodMilliseconds;
    private long _lastUsed = Stopwatch.GetTimestamp();

    public RedisTokenBucketRateLimiter(IConnectionMultiplexer redis, string key, int capacity, int tokensPerPeriod, TimeSpan period)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tokensPerPeriod);
        if (period.TotalMilliseconds < 1 || period.TotalMilliseconds > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(period));
        }
        _database = redis.GetDatabase();
        _key = key;
        _capacity = capacity;
        _tokensPerPeriod = tokensPerPeriod;
        _periodMilliseconds = (long)Math.Ceiling(period.TotalMilliseconds);
    }

    public override TimeSpan? IdleDuration => Stopwatch.GetElapsedTime(Interlocked.Read(ref _lastUsed));

    public override RateLimiterStatistics? GetStatistics() => null;

    // Redis access is asynchronous; the ASP.NET Core middleware follows a failed attempt with AcquireAsync.
    protected override RateLimitLease AttemptAcquireCore(int permitCount)
    {
        Interlocked.Exchange(ref _lastUsed, Stopwatch.GetTimestamp());
        return new RedisRateLimitLease(false, null);
    }

    protected override async ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken)
    {
        Interlocked.Exchange(ref _lastUsed, Stopwatch.GetTimestamp());
        if (permitCount > _capacity)
        {
            return new RedisRateLimitLease(false, null);
        }
        var result = (RedisResult[]?)await _database.ScriptEvaluateAsync(Script,
            [_key], [_capacity, _tokensPerPeriod, _periodMilliseconds, permitCount]).WaitAsync(cancellationToken);
        if (result is null || result.Length != 2)
        {
            throw new InvalidOperationException("Invalid Redis rate limit response.");
        }
        var acquired = (long)result[0] == 1;
        var retry = acquired ? (TimeSpan?)null : TimeSpan.FromMilliseconds((long)result[1]);
        return new RedisRateLimitLease(acquired, retry);
    }

    private sealed class RedisRateLimitLease : RateLimitLease
    {
        private readonly TimeSpan? _retryAfter;

        public RedisRateLimitLease(bool acquired, TimeSpan? retryAfter)
        {
            IsAcquired = acquired;
            _retryAfter = retryAfter;
        }

        public override bool IsAcquired { get; }
        public override IEnumerable<string> MetadataNames => _retryAfter.HasValue ? [MetadataName.RetryAfter.Name] : [];

        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            if (metadataName == MetadataName.RetryAfter.Name && _retryAfter.HasValue)
            {
                metadata = _retryAfter.Value;
                return true;
            }
            metadata = null;
            return false;
        }
    }
}
