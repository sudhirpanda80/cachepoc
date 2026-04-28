using CachingPOC.Core.Interfaces;
using CachingPOC.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace CachingPOC.API.Controllers;

/// <summary>
/// Demonstrates in-process memory caching.
/// Best for: single-instance deployments, reference data, zero-latency requirements.
/// </summary>
[ApiController]
[Route("api/memory")]
[Produces("application/json")]
public sealed class MemoryCacheController(
    IMemoryCacheService memoryCacheService,
    IDropdownRepository dropdownRepository,
    ILogger<MemoryCacheController> logger) : ControllerBase
{
    private static class CacheKeys
    {
        public const string Categories = "memory:dropdowns:categories";
        public const string Countries  = "memory:dropdowns:countries";
        public const string Currencies = "memory:dropdowns:currencies";
    }

    /// <summary>Get categories using memory cache with absolute expiration</summary>
    [HttpGet("categories")]
    [ProducesResponseType<IReadOnlyList<DropdownItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories(CancellationToken ct)
    {
        var data = await memoryCacheService.GetOrSetAsync(
            CacheKeys.Categories,
            factory: dropdownRepository.GetCategoriesAsync,
            options: new CacheEntryOptions
            {
                AbsoluteExpiration = TimeSpan.FromMinutes(10),
            },
            ct: ct);

        Response.Headers["X-Cache-Type"] = "Memory";
        return Ok(data);
    }

    /// <summary>Get countries using memory cache with sliding expiration</summary>
    [HttpGet("countries")]
    [ProducesResponseType<IReadOnlyList<DropdownItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCountries(CancellationToken ct)
    {
        var data = await memoryCacheService.GetOrSetAsync(
            CacheKeys.Countries,
            factory: dropdownRepository.GetCountriesAsync,
            options: new CacheEntryOptions
            {
                AbsoluteExpiration = TimeSpan.FromHours(1),
                SlidingExpiration  = TimeSpan.FromMinutes(15),
            },
            ct: ct);

        Response.Headers["X-Cache-Type"] = "Memory";
        return Ok(data);
    }

    /// <summary>Get currencies — very stable data, long TTL</summary>
    [HttpGet("currencies")]
    [ProducesResponseType<IReadOnlyList<DropdownItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrencies(CancellationToken ct)
    {
        var data = await memoryCacheService.GetOrSetAsync(
            CacheKeys.Currencies,
            factory: dropdownRepository.GetCurrenciesAsync,
            options: new CacheEntryOptions
            {
                AbsoluteExpiration = TimeSpan.FromHours(6),
            },
            ct: ct);

        Response.Headers["X-Cache-Type"] = "Memory";
        return Ok(data);
    }

    /// <summary>Returns cache hit/miss statistics</summary>
    [HttpGet("stats")]
    [ProducesResponseType<CacheStatistics>(StatusCodes.Status200OK)]
    public IActionResult GetStatistics()
        => Ok(memoryCacheService.GetStatistics());

    /// <summary>Invalidate a specific memory cache key</summary>
    [HttpDelete("{key}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Invalidate([FromRoute] string key)
    {
        var fullKey = $"memory:dropdowns:{key}";
        memoryCacheService.Remove(fullKey);
        logger.LogInformation("Memory cache key invalidated: {Key}", fullKey);
        return NoContent();
    }
}
