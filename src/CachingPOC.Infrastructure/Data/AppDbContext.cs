using CachingPOC.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace CachingPOC.Infrastructure.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Country>  Countries  => Set<Country>();
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<Product>  Products   => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        SeedData(modelBuilder);
    }

    private static void SeedData(ModelBuilder modelBuilder)
    {
        // ── Categories ────────────────────────────────────────────────────────
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Electronics",    Code = "ELEC", Description = "Electronic devices and accessories" },
            new Category { Id = 2, Name = "Clothing",       Code = "CLTH", Description = "Apparel and fashion items" },
            new Category { Id = 3, Name = "Books",          Code = "BOOK", Description = "Physical and digital books" },
            new Category { Id = 4, Name = "Home & Garden",  Code = "HOME", Description = "Home improvement and garden products" },
            new Category { Id = 5, Name = "Sports",         Code = "SPRT", Description = "Sports and outdoor equipment" }
        );

        // ── Countries ─────────────────────────────────────────────────────────
        modelBuilder.Entity<Country>().HasData(
            new Country { Id = 1, Name = "United States",   IsoCode2 = "US", IsoCode3 = "USA", PhoneCode = "+1" },
            new Country { Id = 2, Name = "United Kingdom",  IsoCode2 = "GB", IsoCode3 = "GBR", PhoneCode = "+44" },
            new Country { Id = 3, Name = "Germany",         IsoCode2 = "DE", IsoCode3 = "DEU", PhoneCode = "+49" },
            new Country { Id = 4, Name = "France",          IsoCode2 = "FR", IsoCode3 = "FRA", PhoneCode = "+33" },
            new Country { Id = 5, Name = "Japan",           IsoCode2 = "JP", IsoCode3 = "JPN", PhoneCode = "+81" },
            new Country { Id = 6, Name = "Australia",       IsoCode2 = "AU", IsoCode3 = "AUS", PhoneCode = "+61" },
            new Country { Id = 7, Name = "Canada",          IsoCode2 = "CA", IsoCode3 = "CAN", PhoneCode = "+1" }
        );

        // ── Currencies ────────────────────────────────────────────────────────
        modelBuilder.Entity<Currency>().HasData(
            new Currency { Id = 1, Name = "US Dollar",       Code = "USD", Symbol = "$"  },
            new Currency { Id = 2, Name = "British Pound",   Code = "GBP", Symbol = "£"  },
            new Currency { Id = 3, Name = "Euro",            Code = "EUR", Symbol = "€"  },
            new Currency { Id = 4, Name = "Japanese Yen",    Code = "JPY", Symbol = "¥"  },
            new Currency { Id = 5, Name = "Australian Dollar",Code = "AUD", Symbol = "A$" },
            new Currency { Id = 6, Name = "Canadian Dollar", Code = "CAD", Symbol = "C$" }
        );

        // ── Products ──────────────────────────────────────────────────────────
        modelBuilder.Entity<Product>().HasData(
            new Product { Id = 1,  Name = "Laptop Pro 15",     Sku = "ELEC-001", Price = 1299.99m, CategoryId = 1 },
            new Product { Id = 2,  Name = "Wireless Headset",  Sku = "ELEC-002", Price = 149.99m,  CategoryId = 1 },
            new Product { Id = 3,  Name = "Slim Fit Jeans",    Sku = "CLTH-001", Price = 59.99m,   CategoryId = 2 },
            new Product { Id = 4,  Name = "Running Shoes",     Sku = "SPRT-001", Price = 89.99m,   CategoryId = 5 },
            new Product { Id = 5,  Name = "Clean Code (Book)", Sku = "BOOK-001", Price = 39.99m,   CategoryId = 3 }
        );
    }
}
