using System.IO.Compression;
using System.Text;
using System.Text.Json;
using CachingPOC.Core.Interfaces;
using CachingPOC.Core.Models;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace CachingPOC.Infrastructure.Services;

/// <summary>
/// Distributed cache implementation backed by Redis via <see cref="IDistributedCache"/>.
///
/// Features:
///   - JSON serialisation with camelCase naming
///   - Optional Brotli compression for large payloads
///   - Shared across all API instances in a cluster
///   - Survives individual app restarts
///
/// Limitations:
///   - Network round-trip (~1-5 ms) on every miss
///   - No automatic stampede protection (handled at app layer)
/// </summary>
public sealed class DistributedCacheService(
    IDistributedCache distributedCache,
    ILogger<DistributedCacheService> logger) : IDistributedCacheService
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy        = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    private const int CompressionThresholdBytes = 1024; // Compress payloads > 1 KB

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        try
        {
            var bytes = await distributedCache.GetAsync(key, ct);
            if (bytes is null or { Length: 0 })
            {
                logger.LogDebug("Distributed cache MISS for key: {Key}", key);
                return default;
            }

            logger.LogDebug("Distributed cache HIT for key: {Key}", key);
            return Deserialize<T>(bytes);
        }
        catch (Exception ex)
        {
            // Treat Redis failures as a cache miss — never crash the request
            logger.LogError(ex, "Distributed cache GET failed for key: {Key}", key);
            return default;
        }
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        CacheEntryOptions? options = null,
        CancellationToken ct = default)
    {
        try
        {
            var bytes      = Serialize(value);
            var entryOpts  = BuildDistributedCacheEntryOptions(options);

            await distributedCache.SetAsync(key, bytes, entryOpts, ct);

            logger.LogInformation(
                "Distributed cache SET key: {Key} | size: {Size} bytes | expiry: {Expiry}",
                key, bytes.Length, options?.AbsoluteExpiration);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Distributed cache SET failed for key: {Key}", key);
            // Non-fatal: the data was still returned to the caller from the source
        }
    }

    public async Task<T> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken ct = default)
    {
        var cached = await GetAsync<T>(key, ct);
        if (cached is not null) return cached;

        logger.LogDebug("Invoking factory for distributed cache key: {Key}", key);
        var value = await factory(ct);

        await SetAsync(key, value, options, ct);
        return value;
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        try
        {
            await distributedCache.RemoveAsync(key, ct);
            logger.LogInformation("Distributed cache REMOVED key: {Key}", key);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Distributed cache REMOVE failed for key: {Key}", key);
        }
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Serialisation helpers (JSON + optional Brotli compression)
    // ──────────────────────────────────────────────────────────────────────────

    private static byte[] Serialize<T>(T value)
    {
        var json      = JsonSerializer.SerializeToUtf8Bytes(value, _jsonOptions);
        if (json.Length < CompressionThresholdBytes) return json;

        // Prefix compressed payload with a marker byte so we know to decompress
        using var ms       = new MemoryStream();
        ms.WriteByte(0x01); // compressed marker
        using (var brotli  = new BrotliStream(ms, CompressionLevel.Fastest, leaveOpen: true))
            brotli.Write(json, 0, json.Length);

        return ms.ToArray();
    }

    private static T Deserialize<T>(byte[] bytes)
    {
        // Check for compression marker
        if (bytes.Length > 0 && bytes[0] == 0x01)
        {
            using var compressed   = new MemoryStream(bytes, 1, bytes.Length - 1);
            using var brotli       = new BrotliStream(compressed, CompressionMode.Decompress);
            using var decompressed = new MemoryStream();
            brotli.CopyTo(decompressed);
            return JsonSerializer.Deserialize<T>(decompressed.ToArray(), _jsonOptions)!;
        }

        return JsonSerializer.Deserialize<T>(bytes, _jsonOptions)!;
    }

    private static DistributedCacheEntryOptions BuildDistributedCacheEntryOptions(
        CacheEntryOptions? options)
    {
        var resolved = options ?? new CacheEntryOptions();
        var entry    = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = resolved.AbsoluteExpiration,
        };

        if (resolved.SlidingExpiration.HasValue)
            entry.SlidingExpiration = resolved.SlidingExpiration;

        return entry;
    }
}
