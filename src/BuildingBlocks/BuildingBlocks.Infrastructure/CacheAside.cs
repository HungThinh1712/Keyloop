using System.Text.Json;
using BuildingBlocks.Observability;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace BuildingBlocks.Infrastructure;

public sealed class RedisConnector
{
    public IConnectionMultiplexer? Connection { get; }

    public RedisConnector(IConfiguration configuration, ILogger<RedisConnector> logger)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(logger);
        var redis = configuration.GetConnectionString("Redis");
        if (string.IsNullOrWhiteSpace(redis))
        {
            return;
        }

        try
        {
            Connection = ConnectionMultiplexer.Connect(redis);
        }
        catch (RedisException exception)
        {
            logger.LogWarning(exception, "Redis is unavailable. Reads will use the database.");
        }
    }
}

public sealed class CacheAside
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IConnectionMultiplexer? _redis;
    private readonly ILogger<CacheAside> _logger;

    public CacheAside(RedisConnector connector, ILogger<CacheAside> logger)
    {
        ArgumentNullException.ThrowIfNull(connector);
        ArgumentNullException.ThrowIfNull(logger);
        _redis = connector.Connection;
        _logger = logger;
    }

    public async Task<T?> GetOrCreateAsync<T>(string key, Func<CancellationToken, Task<T?>> factory, TimeSpan ttl, CancellationToken cancellationToken)
    {
        var cached = await ReadAsync<T>(key);
        if (cached is not null)
        {
            BookingMetrics.CacheHits.Add(1);
            return cached;
        }

        BookingMetrics.CacheMisses.Add(1);
        var created = await factory(cancellationToken);
        if (created is not null)
        {
            await WriteAsync(key, created, ttl);
        }

        return created;
    }

    public async Task RemoveAsync(string key)
    {
        if (_redis is null || !_redis.IsConnected)
        {
            return;
        }

        try
        {
            await _redis.GetDatabase().KeyDeleteAsync(key);
        }
        catch (RedisException exception)
        {
            _logger.LogWarning(exception, "Cache invalidation failed for {CacheKey}", key);
        }
    }

    private async Task<T?> ReadAsync<T>(string key)
    {
        if (_redis is null || !_redis.IsConnected)
        {
            return default;
        }

        try
        {
            var value = await _redis.GetDatabase().StringGetAsync(key);
            if (!value.HasValue)
            {
                return default;
            }

            return JsonSerializer.Deserialize<T>(value.ToString(), JsonOptions);
        }
        catch (Exception exception) when (exception is RedisException or JsonException)
        {
            _logger.LogWarning(exception, "Cache read failed for {CacheKey}", key);
            return default;
        }
    }

    private async Task WriteAsync<T>(string key, T value, TimeSpan ttl)
    {
        if (_redis is null || !_redis.IsConnected)
        {
            return;
        }

        try
        {
            var lockKey = key + ":lock";
            var database = _redis.GetDatabase();
            var acquired = await database.StringSetAsync(lockKey, "1", TimeSpan.FromSeconds(2), When.NotExists);
            if (!acquired)
            {
                return;
            }

            await database.StringSetAsync(key, JsonSerializer.Serialize(value, JsonOptions), ttl);
        }
        catch (RedisException exception)
        {
            _logger.LogWarning(exception, "Cache write failed for {CacheKey}", key);
        }
    }
}
