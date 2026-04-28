namespace CachingPOC.Core.Models;

/// <summary>Generic dropdown item for UI binding</summary>
public sealed record DropdownItem(int Value, string Label, string? Extra = null);

/// <summary>Cache configuration options per feature</summary>
public sealed class CacheEntryOptions
{
    public TimeSpan AbsoluteExpiration { get; init; } = TimeSpan.FromMinutes(5);
    public TimeSpan? SlidingExpiration { get; init; }
    public TimeSpan? FailSafeDuration { get; init; }     // How long stale data can be served
    public TimeSpan? EagerRefreshThreshold { get; init; } // Start refresh when this much TTL remains
    public TimeSpan? FactoryTimeout { get; init; }        // Hard timeout for the data factory
}

/// <summary>Cache hit/miss statistics per cache type</summary>
public sealed class CacheStatistics
{
    public string CacheType { get; init; } = default!;
    public long Hits { get; set; }
    public long Misses { get; set; }
    public long Errors { get; set; }
    public long FailSafeActivations { get; set; }
    public double HitRatio => Hits + Misses == 0 ? 0 : (double)Hits / (Hits + Misses) * 100;
}

/// <summary>Wraps a cached result with metadata for diagnostic endpoints</summary>
public sealed class CachedResult<T>
{
    public T Data { get; init; } = default!;
    public string CacheType { get; init; } = default!;
    public bool IsFromCache { get; init; }
    public bool IsStale { get; init; }
    public DateTime? CachedAt { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public string? CacheKey { get; init; }
}
