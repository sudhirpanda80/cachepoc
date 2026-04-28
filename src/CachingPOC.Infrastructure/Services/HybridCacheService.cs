using CachingPOC.Core.Interfaces;
using CachingPOC.Core.Models;
using Microsoft.Extensions.Logging;
using ZiggyCreatures.Caching.Fusion;

namespace CachingPOC.Infrastructure.Services;

/// <summary>
/// Hybrid cache implementation using ZiggyCreatures.FusionCache.
///
/// Architecture:
///   L1: In-process IMemoryCache  (zero-latency reads)
///   L2: Redis IDistributedCache  (shared across nodes)
///   Backplane: Redis pub/sub      (sync L1 evictions cluster-wide)
///
/// Advanced features enabled:
/// ┌─────────────────────┬──────────────────────────────────────────────────┐
/// │ Feature             │ Behaviour                                        │
/// ├─────────────────────┼──────────────────────────────────────────────────┤
/// │ Fail-Safe           │ Serve stale L1/L2 data when the DB/factory fails │
/// │ Eager Refresh       │ Refresh proactively before the entry expires      │
/// │ Factory Timeout     │ Hard deadline for the data-factory call           │
/// │ Stampede Protection │ One factory call per key, even under burst load   │
/// │ Auto-Recovery       │ Re-hydrate L1 from L2 after transient failures    │
/// │ Backplane           │ Evict stale L1 on every node when one invalidates │
/// └─────────────────────┴──────────────────────────────────────────────────┘
/// </summary>
public sealed class HybridCacheService(
    IFusionCache fusionCache,
    ILogger<HybridCacheService> logger) : IHybridCacheService
{
    public async Task<T> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken ct = default)
    {
        var fusionOptions = BuildFusionCacheEntryOptions(options);

        logger.LogDebug("HybridCache GetOrSet for key: {Key}", key);

        // FusionCache handles all complexity internally:
        //   1. Check L1 (memory) — return immediately if hit
        //   2. Check L2 (Redis)  — populate L1 and return if hit
        //   3. Call factory      — protected by stampede guard (single concurrent call)
        //   4. On factory error  — activate fail-safe if stale data available
        //   5. Populate both L1 + L2 on success
        return await fusionCache.GetOrSetAsync<T>(
            key,
            async (ctx, token) =>
            {
                logger.LogInformation(
                    "HybridCache factory executing for key: {Key} (fail-safe available: {FailSafe})",
                    key, ctx.HasStaleValue);

                return await factory(token);
            },
            default,
            fusionOptions,
            token: ct);
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        // RemoveAsync publishes a backplane message so every node evicts its L1 entry
        await fusionCache.RemoveAsync(key, token: ct);
        logger.LogInformation("HybridCache REMOVED key: {Key} (backplane notified)", key);
    }

    public async Task ExpireAsync(string key, CancellationToken ct = default)
    {
        // Expire (not remove) — the entry stays in L2 for fail-safe but is logically stale
        await fusionCache.ExpireAsync(key, token: ct);
        logger.LogInformation("HybridCache EXPIRED key: {Key}", key);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Private: build FusionCacheEntryOptions from our domain model
    // ──────────────────────────────────────────────────────────────────────────

    private static FusionCacheEntryOptions BuildFusionCacheEntryOptions(CacheEntryOptions? options)
    {
        var resolved = options ?? new CacheEntryOptions();

        var fusionOptions = new FusionCacheEntryOptions
        {
            // L1 duration (memory)
            Duration = resolved.AbsoluteExpiration,

            // ── Fail-Safe ──────────────────────────────────────────────────
            // When the factory throws, FusionCache checks if a stale (expired) entry
            // still exists in L1/L2. If so, it returns it instead of propagating the error.
            IsFailSafeEnabled          = resolved.FailSafeDuration.HasValue,
            FailSafeMaxDuration        = resolved.FailSafeDuration ?? TimeSpan.FromHours(2),
            FailSafeThrottleDuration   = TimeSpan.FromSeconds(30), // retry interval after fail-safe activation

            // ── Factory Timeout ────────────────────────────────────────────
            // Hard deadline for the factory. If exceeded and fail-safe is enabled,
            // FusionCache returns stale data; otherwise it throws.
            FactoryHardTimeout         = resolved.FactoryTimeout ?? TimeSpan.FromSeconds(5),

            // Soft timeout: factory can still complete in the background even after
            // the soft timeout fires. The caller gets a tentative stale value immediately.
            FactorySoftTimeout         = resolved.FactoryTimeout.HasValue
                                           ? resolved.FactoryTimeout.Value / 2
                                           : TimeSpan.FromSeconds(2),

            // ── Eager Refresh ──────────────────────────────────────────────
            // When remaining TTL drops below this threshold, FusionCache kicks off a
            // background refresh while still returning the current (fresh-enough) value.
            // This avoids latency spikes at expiry boundaries.
            EagerRefreshThreshold      = resolved.EagerRefreshThreshold.HasValue
                                           ? (float)(resolved.EagerRefreshThreshold.Value.TotalSeconds
                                               / resolved.AbsoluteExpiration.TotalSeconds)
                                           : 0.2f, // default: refresh when 20% TTL remains

            // ── Stampede Protection ────────────────────────────────────────
            // Enabled automatically by FusionCache: only ONE factory call per key
            // is allowed at a time; concurrent callers wait for the result.
            // No additional configuration needed.

            // ── L2 (Distributed) settings ──────────────────────────────────
            DistributedCacheDuration   = resolved.AbsoluteExpiration * 2, // L2 lives longer for fail-safe
            DistributedCacheFailSafeMaxDuration = resolved.FailSafeDuration ?? TimeSpan.FromHours(4),
        };

        return fusionOptions;
    }
}
