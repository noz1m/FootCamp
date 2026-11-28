using System.Text.Json;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Infrastructure.RedisCache.RedisCacheService;

public class RedisCacheService(
    IConnectionMultiplexer redis,
    ILogger<RedisCacheService> logger) : IRedisCacheService
{
    private readonly IDatabase _db = redis.GetDatabase();

    private static readonly TimeSpan DefaultExpiry = TimeSpan.FromMinutes(30);

    private static long _lastUnavailableWarningTicks;

    // Кеш необязателен: если Redis недоступен, работаем напрямую с БД без ожидания таймаута (3 с на каждую операцию).
    // Предупреждение пишем не чаще раза в минуту, чтобы не засорять лог.
    private bool IsAvailable()
    {
        if (redis.IsConnected)
            return true;

        var now = DateTime.UtcNow.Ticks;
        var last = Interlocked.Read(ref _lastUnavailableWarningTicks);
        if (now - last > TimeSpan.TicksPerMinute &&
            Interlocked.CompareExchange(ref _lastUnavailableWarningTicks, now, last) == last)
            logger.LogWarning("Redis is not connected — caching is skipped until it becomes available.");

        return false;
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        if (!IsAvailable())
            return default;

        try
        {
            var value = await _db.StringGetAsync(key);
            if (value.IsNullOrEmpty)
                return default;

            return JsonSerializer.Deserialize<T>(value.ToString()!);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Redis GET error for key: {Key}", key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
    {
        if (!IsAvailable())
            return;

        try
        {
            var json = JsonSerializer.Serialize(value);
            await _db.StringSetAsync(key, json, expiry ?? DefaultExpiry);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Redis SET error for key: {Key}", key);
        }
    }

    public async Task RemoveAsync(string key)
    {
        if (!IsAvailable())
            return;

        try
        {
            await _db.KeyDeleteAsync(key);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Redis REMOVE error for key: {Key}", key);
        }
    }

    public async Task RemoveByPatternAsync(string pattern)
    {
        if (!IsAvailable())
            return;

        try
        {
            var server = redis.GetServer(redis.GetEndPoints().First());
            var keys = server.Keys(pattern: pattern).ToArray();
            if (keys.Length > 0)
                await _db.KeyDeleteAsync(keys);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Redis REMOVE BY PATTERN error for pattern: {Pattern}", pattern);
        }
    }
}