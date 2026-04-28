using CachingPOC.Core.Interfaces;
using CachingPOC.Infrastructure.Data;
using CachingPOC.Infrastructure.Repositories;
using CachingPOC.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using ZiggyCreatures.Caching.Fusion;
using ZiggyCreatures.Caching.Fusion.Backplane.StackExchangeRedis;
using ZiggyCreatures.Caching.Fusion.Serialization.SystemTextJson;

namespace CachingPOC.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddDatabase(configuration)
            .AddMemoryCaching()
            .AddDistributedCaching(configuration)
            .AddHybridCaching(configuration)
            .AddRepositories();

        return services;
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Database
    // ──────────────────────────────────────────────────────────────────────────

    private static IServiceCollection AddDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is required.");

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseSqlite(connectionString);
            options.ConfigureWarnings(w =>
                w.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        return services;
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Memory Cache (L1 only)
    // ──────────────────────────────────────────────────────────────────────────

    private static IServiceCollection AddMemoryCaching(this IServiceCollection services)
    {
        services.AddMemoryCache(opts =>
        {
            opts.SizeLimit              = 1000;   // max cache entries
            opts.CompactionPercentage   = 0.25;   // remove 25% when limit hit
            opts.ExpirationScanFrequency = TimeSpan.FromMinutes(1);
        });

        services.AddSingleton<IMemoryCacheService, MemoryCacheService>();

        return services;
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Distributed Cache — Redis (L2 only)
    // ──────────────────────────────────────────────────────────────────────────

    private static IServiceCollection AddDistributedCaching(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var redisConnectionString = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("Connection string 'Redis' is required.");

        services.AddStackExchangeRedisCache(opts =>
        {
            opts.Configuration    = redisConnectionString;
            opts.InstanceName     = "CachingPOC:";  // key prefix namespace
            opts.ConfigurationOptions = ConfigurationOptions.Parse(redisConnectionString);
            opts.ConfigurationOptions.ConnectRetry  = 5;
            opts.ConfigurationOptions.ReconnectRetryPolicy = new LinearRetry(1000);
            opts.ConfigurationOptions.AbortOnConnectFail = false; // ← Auto-recovery: don't crash on startup
        });

        services.AddSingleton<IDistributedCacheService, DistributedCacheService>();

        return services;
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Hybrid Cache — FusionCache (L1 + L2 + Backplane)
    // ──────────────────────────────────────────────────────────────────────────

    private static IServiceCollection AddHybridCaching(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var redisConnectionString = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("Connection string 'Redis' is required.");

        services.AddFusionCache()
            .WithDefaultEntryOptions(defaults =>
            {
                defaults.Duration              = TimeSpan.FromMinutes(5);
                defaults.IsFailSafeEnabled     = true;
                defaults.FailSafeMaxDuration   = TimeSpan.FromHours(2);
                defaults.FailSafeThrottleDuration = TimeSpan.FromSeconds(30);
                defaults.FactoryHardTimeout    = TimeSpan.FromSeconds(5);
                defaults.FactorySoftTimeout    = TimeSpan.FromSeconds(2);
                defaults.EagerRefreshThreshold = 0.2f; // refresh at 20% remaining TTL
            })
            // L2: plug in the distributed Redis cache (already registered above)
            .WithDistributedCache(
                sp => sp.GetRequiredService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>())
            // Serializer for L2 payloads
            .WithSystemTextJsonSerializer()
            // Backplane: Redis pub/sub for cross-node L1 invalidation
            .WithStackExchangeRedisBackplane(opts =>
            {
                opts.Configuration = redisConnectionString;
            });

        services.AddSingleton<IHybridCacheService, HybridCacheService>();

        return services;
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Repositories
    // ──────────────────────────────────────────────────────────────────────────

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IDropdownRepository, DropdownRepository>();
        return services;
    }
}
