using CachingPOC.Core.Interfaces;
using CachingPOC.Core.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace CachingPOC.Infrastructure.Services;

/// <summary>
/// In-process memory cache implementation using <see cref="IMemoryCache"/>.
///
/// Suitable for:
///   - Single-instance deployments
///   - Frequently-read, rarely-changed reference data (dropdowns, config)
///   - Sub-millisecond latency requirements
///
/// Limitations:
///   - Not shared across multiple API instances
///   - Lost on app restart
/// </summary>
public sealed class MemoryCacheService(
    IMemoryCache cache,
    ILogger<MemoryCacheService> logger) : IMemoryCacheService
{
    // Thread-safe counters for observability
    private long _hits;
    private long _misses;
    private long _errors;

    public async Task<T> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken ct = default)
    {
        if (cache.TryGetValue(key, out T? cached) && cached is not null)
        {
            Interlocked.Increment(ref _hits);
            logger.LogDebug("Memory cache HIT for key: {Key}", key);
            return cached;
        }

        Interlocked.Increment(ref _misses);
        logger.LogDebug("Memory cache MISS for key: {Key}. Fetching from source", key);

        try
        {
            var value = await factory(ct);

            var entryOptions = BuildMemoryCacheEntryOptions(options);
            cache.Set(key, value, entryOptions);

            logger.LogInformation("Memory cache SET key: {Key} with expiry: {Expiry}",
                key, options?.AbsoluteExpiration ?? TimeSpan.FromMinutes(5));

            return value;
        }
        catch (Exception ex)
        {
            Interlocked.Increment(ref _errors);
            logger.LogError(ex, "Error fetching data for cache key: {Key}", key);
            throw;
        }
    }

    public void Remove(string key)
    {
        cache.Remove(key);
        logger.LogInformation("Memory cache REMOVED key: {Key}", key);
    }

    public CacheStatistics GetStatistics() => new()
    {
        CacheType = "Memory",
        Hits   = Interlocked.Read(ref _hits),
        Misses = Interlocked.Read(ref _misses),
        Errors = Interlocked.Read(ref _errors),
    };

    // ──────────────────────────────────────────────────────────────────────────
    // Private helpers
    // ──────────────────────────────────────────────────────────────────────────

    private static MemoryCacheEntryOptions BuildMemoryCacheEntryOptions(CacheEntryOptions? options)
    {
        var resolved = options ?? new CacheEntryOptions();
        var entry    = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = resolved.AbsoluteExpiration,
        };

        if (resolved.SlidingExpiration.HasValue)
            entry.SlidingExpiration = resolved.SlidingExpiration;

        // Each entry counts as 1 unit toward the SizeLimit configured at startup
        entry.Size = 1;

        // Priority hint — keep dropdown data in memory under pressure
        entry.SetPriority(CacheItemPriority.High);

        return entry;
    }
}
