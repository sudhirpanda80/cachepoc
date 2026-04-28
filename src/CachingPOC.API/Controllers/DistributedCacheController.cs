using CachingPOC.Core.Interfaces;
using CachingPOC.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace CachingPOC.API.Controllers;

/// <summary>
/// Demonstrates distributed Redis caching.
/// Best for: multi-instance deployments, data that must survive restarts.
/// </summary>
[ApiController]
[Route("api/distributed")]
[Produces("application/json")]
public sealed class DistributedCacheController(
    IDistributedCacheService distributedCacheService,
    IDropdownRepository dropdownRepository,
    ILogger<DistributedCacheController> logger) : ControllerBase
{
    private static class CacheKeys
    {
        public const string Categories = "dist:dropdowns:categories";
        public const string Countries  = "dist:dropdowns:countries";
        public const string Currencies = "dist:dropdowns:currencies";
        public const string Products   = "dist:dropdowns:products";
    }

    /// <summary>Categories via Redis — shared across all API instances</summary>
    [HttpGet("categories")]
    [ProducesResponseType<IReadOnlyList<DropdownItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories(CancellationToken ct)
    {
        var data = await distributedCacheService.GetOrSetAsync(
            CacheKeys.Categories,
            factory: dropdownRepository.GetCategoriesAsync,
            options: new CacheEntryOptions
            {
                AbsoluteExpiration = TimeSpan.FromMinutes(15),
            },
            ct: ct);

        Response.Headers["X-Cache-Type"] = "Distributed-Redis";
        return Ok(data);
    }

    /// <summary>Countries via Redis with compression (large payload demo)</summary>
    [HttpGet("countries")]
    [ProducesResponseType<IReadOnlyList<DropdownItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCountries(CancellationToken ct)
    {
        var data = await distributedCacheService.GetOrSetAsync(
            CacheKeys.Countries,
            factory: dropdownRepository.GetCountriesAsync,
            options: new CacheEntryOptions
            {
                AbsoluteExpiration = TimeSpan.FromHours(2),
                SlidingExpiration  = TimeSpan.FromMinutes(20),
            },
            ct: ct);

        Response.Headers["X-Cache-Type"] = "Distributed-Redis";
        return Ok(data);
    }

    /// <summary>Currencies via Redis</summary>
    [HttpGet("currencies")]
    [ProducesResponseType<IReadOnlyList<DropdownItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrencies(CancellationToken ct)
    {
        var data = await distributedCacheService.GetOrSetAsync(
            CacheKeys.Currencies,
            factory: dropdownRepository.GetCurrenciesAsync,
            options: new CacheEntryOptions { AbsoluteExpiration = TimeSpan.FromHours(6) },
            ct: ct);

        Response.Headers["X-Cache-Type"] = "Distributed-Redis";
        return Ok(data);
    }

    /// <summary>Products via Redis</summary>
    [HttpGet("products")]
    [ProducesResponseType<IReadOnlyList<DropdownItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProducts(CancellationToken ct)
    {
        var data = await distributedCacheService.GetOrSetAsync(
            CacheKeys.Products,
            factory: dropdownRepository.GetProductsAsync,
            options: new CacheEntryOptions { AbsoluteExpiration = TimeSpan.FromMinutes(5) },
            ct: ct);

        Response.Headers["X-Cache-Type"] = "Distributed-Redis";
        return Ok(data);
    }

    /// <summary>Invalidate a specific Redis cache key</summary>
    [HttpDelete("{key}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Invalidate([FromRoute] string key, CancellationToken ct)
    {
        var fullKey = $"dist:dropdowns:{key}";
        await distributedCacheService.RemoveAsync(fullKey, ct);
        logger.LogInformation("Distributed cache key invalidated: {Key}", fullKey);
        return NoContent();
    }

    /// <summary>Seed the cache explicitly (useful for warming on startup)</summary>
    [HttpPost("warm")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> WarmCache(CancellationToken ct)
    {
        await Task.WhenAll(
            distributedCacheService.GetOrSetAsync(CacheKeys.Categories, dropdownRepository.GetCategoriesAsync, ct: ct),
            distributedCacheService.GetOrSetAsync(CacheKeys.Countries,  dropdownRepository.GetCountriesAsync,  ct: ct),
            distributedCacheService.GetOrSetAsync(CacheKeys.Currencies, dropdownRepository.GetCurrenciesAsync, ct: ct),
            distributedCacheService.GetOrSetAsync(CacheKeys.Products,   dropdownRepository.GetProductsAsync,   ct: ct)
        );

        return Ok(new { Message = "Cache warmed successfully", Keys = new[] { "categories", "countries", "currencies", "products" } });
    }
}
