using CachingPOC.Core.Entities;
using CachingPOC.Core.Models;

namespace CachingPOC.Core.Interfaces;

// ──────────────────────────────────────────────────────────────────────────────
// Repository
// ──────────────────────────────────────────────────────────────────────────────

public interface IDropdownRepository
{
    Task<IReadOnlyList<DropdownItem>> GetCategoriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<DropdownItem>> GetCountriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<DropdownItem>> GetCurrenciesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<DropdownItem>> GetProductsAsync(CancellationToken ct = default);
}

// ──────────────────────────────────────────────────────────────────────────────
// Cache service abstractions
// ──────────────────────────────────────────────────────────────────────────────

/// <summary>In-process memory cache (single-node)</summary>
public interface IMemoryCacheService
{
    Task<T> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken ct = default);

    void Remove(string key);

    CacheStatistics GetStatistics();
}

/// <summary>Out-of-process Redis cache (multi-node)</summary>
public interface IDistributedCacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);

    Task SetAsync<T>(
        string key,
        T value,
        CacheEntryOptions? options = null,
        CancellationToken ct = default);

    Task<T> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken ct = default);

    Task RemoveAsync(string key, CancellationToken ct = default);
}

/// <summary>
/// Hybrid cache using ZiggyCreatures.FusionCache:
/// L1 (memory) + L2 (Redis) + backplane + fail-safe + stampede protection.
/// </summary>
public interface IHybridCacheService
{
    /// <summary>Get or set with full FusionCache feature set</summary>
    Task<T> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken ct = default);

    /// <summary>Invalidate across all nodes via backplane</summary>
    Task RemoveAsync(string key, CancellationToken ct = default);

    /// <summary>Force eager refresh on next request</summary>
    Task ExpireAsync(string key, CancellationToken ct = default);
}
