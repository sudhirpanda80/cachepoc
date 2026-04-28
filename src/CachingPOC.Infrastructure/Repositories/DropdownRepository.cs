using CachingPOC.Core.Interfaces;
using CachingPOC.Core.Models;
using CachingPOC.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CachingPOC.Infrastructure.Repositories;

/// <summary>
/// Repository that fetches dropdown data directly from the database.
/// In the caching layer, calls to this repository are wrapped by the
/// appropriate cache service — the repository itself is cache-agnostic.
/// </summary>
public sealed class DropdownRepository(
    AppDbContext dbContext,
    ILogger<DropdownRepository> logger) : IDropdownRepository
{
    public async Task<IReadOnlyList<DropdownItem>> GetCategoriesAsync(CancellationToken ct = default)
    {
        logger.LogInformation("Fetching categories from database");

        return await dbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new DropdownItem(c.Id, c.Name, c.Code))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DropdownItem>> GetCountriesAsync(CancellationToken ct = default)
    {
        logger.LogInformation("Fetching countries from database");

        return await dbContext.Countries
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new DropdownItem(c.Id, c.Name, c.IsoCode2))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DropdownItem>> GetCurrenciesAsync(CancellationToken ct = default)
    {
        logger.LogInformation("Fetching currencies from database");

        return await dbContext.Currencies
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new DropdownItem(c.Id, $"{c.Name} ({c.Symbol})", c.Code))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DropdownItem>> GetProductsAsync(CancellationToken ct = default)
    {
        logger.LogInformation("Fetching products from database");

        return await dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .OrderBy(p => p.Name)
            .Select(p => new DropdownItem(p.Id, p.Name, p.Sku))
            .ToListAsync(ct);
    }
}
