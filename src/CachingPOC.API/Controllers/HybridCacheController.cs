using CachingPOC.Core.Interfaces;
using CachingPOC.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace CachingPOC.API.Controllers;

/// <summary>
/// Demonstrates hybrid caching (FusionCache) with all advanced features:
///   - Fail-Safe        : serve stale data on DB failure
///   - Eager Refresh    : background refresh before TTL hits zero
///   - Factory Timeout  : hard deadline on data fetching
///   - Stampede Protect : single factory call under concurrent load
///   - Auto Recovery    : recover L2 after transient Redis failures
///   - Backplane        : cross-node L1 invalidation via Redis pub/sub
/// </summary>
[ApiController]
[Route("api/hybrid")]
[Produces("application/json")]
public sealed class HybridCacheController(
    IHybridCacheService hybridCacheService,
    IDropdownRepository dropdownRepository,
    ILogger<HybridCacheController> logger) : ControllerBase
{
    private static class CacheKeys
    {
        public const string Categories = "hybrid:dropdowns:categories";
        public const string Countries  = "hybrid:dropdowns:countries";
        public const string Currencies = "hybrid:dropdowns:currencies";
        public const string Products   = "hybrid:dropdowns:products";
    }

    /// <summary>
    /// Categories with FAIL-SAFE + STAMPEDE PROTECTION.
    /// If the DB is down, FusionCache returns the last known stale value for up to 2 hours.
    /// Under burst load, only ONE DB call fires — all other callers wait for the single result.
    /// </summary>
    [HttpGet("categories")]
    [ProducesResponseType<IReadOnlyList<DropdownItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories(CancellationToken ct)
    {
        var data = await hybridCacheService.GetOrSetAsync(
            CacheKeys.Categories,
            factory: dropdownRepository.GetCategoriesAsync,
            options: new CacheEntryOptions
            {
                AbsoluteExpiration  = TimeSpan.FromMinutes(5),
                FailSafeDuration    = TimeSpan.FromHours(2),    // ← fail-safe: serve stale for 2h on DB error
                FactoryTimeout      = TimeSpan.FromSeconds(5),  // ← factory timeout: give up after 5s
            },
            ct: ct);

        AddCacheHeaders("Hybrid-FusionCache", "FailSafe+StampedeProtection");
        return Ok(data);
    }

    /// <summary>
    /// Products with EAGER REFRESH + FACTORY TIMEOUT.
    /// When only 20% of TTL remains, FusionCache triggers a background refresh.
    /// The current request still gets the (still-fresh-enough) cached value immediately.
    /// The factory also has a hard 3-second deadline — if exceeded, fail-safe activates.
    /// </summary>
    [HttpGet("products")]
    [ProducesResponseType<IReadOnlyList<DropdownItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProducts(CancellationToken ct)
    {
        var data = await hybridCacheService.GetOrSetAsync(
            CacheKeys.Products,
            factory: dropdownRepository.GetProductsAsync,
            options: new CacheEntryOptions
            {
                AbsoluteExpiration    = TimeSpan.FromMinutes(3),
                EagerRefreshThreshold = TimeSpan.FromSeconds(36), // refresh when 20% of 3min (36s) remains
                FailSafeDuration      = TimeSpan.FromMinutes(30),
                FactoryTimeout        = TimeSpan.FromSeconds(3),  // ← strict timeout: 3s hard limit
            },
            ct: ct);

        AddCacheHeaders("Hybrid-FusionCache", "EagerRefresh+FactoryTimeout");
        return Ok(data);
    }

    /// <summary>
    /// Countries with BACKPLANE-AWARE caching.
    /// When any node calls /api/hybrid/invalidate/countries, the backplane
    /// notifies all other API instances to evict their L1 (memory) copy.
    /// This ensures no node serves stale data after an update.
    /// </summary>
    [HttpGet("countries")]
    [ProducesResponseType<IReadOnlyList<DropdownItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCountries(CancellationToken ct)
    {
        var data = await hybridCacheService.GetOrSetAsync(
            CacheKeys.Countries,
            factory: dropdownRepository.GetCountriesAsync,
            options: new CacheEntryOptions
            {
                AbsoluteExpiration = TimeSpan.FromHours(1),
                FailSafeDuration   = TimeSpan.FromHours(4),
            },
            ct: ct);

        AddCacheHeaders("Hybrid-FusionCache", "Backplane+FailSafe");
        return Ok(data);
    }

    /// <summary>
    /// Currencies with ALL features combined.
    /// </summary>
    [HttpGet("currencies")]
    [ProducesResponseType<IReadOnlyList<DropdownItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrencies(CancellationToken ct)
    {
        var data = await hybridCacheService.GetOrSetAsync(
            CacheKeys.Currencies,
            factory: dropdownRepository.GetCurrenciesAsync,
            options: new CacheEntryOptions
            {
                AbsoluteExpiration    = TimeSpan.FromHours(6),
                FailSafeDuration      = TimeSpan.FromHours(24), // currencies rarely change
                EagerRefreshThreshold = TimeSpan.FromHours(1),  // refresh 1h before expiry
                FactoryTimeout        = TimeSpan.FromSeconds(5),
            },
            ct: ct);

        AddCacheHeaders("Hybrid-FusionCache", "AllFeatures");
        return Ok(data);
    }

    /// <summary>
    /// Invalidate a cache key across ALL nodes via the backplane.
    /// Call this after updating data in the database.
    /// Redis pub/sub ensures every API instance evicts its in-memory copy.
    /// </summary>
    [HttpPost("invalidate/{key}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Invalidate([FromRoute] string key, CancellationToken ct)
    {
        var fullKey = $"hybrid:dropdowns:{key}";
        await hybridCacheService.RemoveAsync(fullKey, ct);

        logger.LogInformation(
            "Hybrid cache key '{Key}' invalidated via backplane across all nodes", fullKey);

        return Ok(new
        {
            Message    = $"Cache key '{key}' invalidated across all nodes",
            BackplaneNotified = true,
            Timestamp  = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Soft-expire (not remove) a key — it stays in L2 for fail-safe reads
    /// but will trigger a refresh on the next request.
    /// </summary>
    [HttpPost("expire/{key}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Expire([FromRoute] string key, CancellationToken ct)
    {
        var fullKey = $"hybrid:dropdowns:{key}";
        await hybridCacheService.ExpireAsync(fullKey, ct);

        return Ok(new
        {
            Message   = $"Cache key '{key}' expired (stale value retained for fail-safe)",
            Timestamp = DateTime.UtcNow
        });
    }

    // ──────────────────────────────────────────────────────────────────────────

    private void AddCacheHeaders(string cacheType, string features)
    {
        Response.Headers["X-Cache-Type"]     = cacheType;
        Response.Headers["X-Cache-Features"] = features;
    }
}
