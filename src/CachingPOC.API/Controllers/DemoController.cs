using System.Diagnostics;
using CachingPOC.Core.Interfaces;
using CachingPOC.Core.Models;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CachingPOC.API.Controllers;

/// <summary>
/// Interactive caching demo endpoints.
/// Every factory includes a 500 ms simulated DB delay so cache hits vs misses are
/// immediately obvious from response time alone — no tooling needed.
///
/// Suggested demo order:
///   1. Memory     GET /api/demo/memory/categories
///   2. Redis      GET /api/demo/redis/categories
///   3. Hybrid     GET /api/demo/hybrid/layers
///   4. Stampede   POST /api/demo/hybrid/stampede
///   5. Fail-Safe  GET /api/demo/hybrid/failsafe  →  ?simulateFailure=true
///   6. Eager      GET /api/demo/hybrid/eager-refresh  (wait 24s, call again)
///   7. Stats      GET /api/demo/stats
/// </summary>
[ApiController]
[Route("api/demo")]
[Produces("application/json")]
[SwaggerTag("Interactive demo — call each endpoint twice and watch the timing drop")]
public sealed class DemoController(
    IMemoryCacheService memoryCacheService,
    IDistributedCacheService distributedCacheService,
    IHybridCacheService hybridCacheService,
    IDropdownRepository dropdownRepository,
    ILogger<DemoController> logger) : ControllerBase
{
    // Artificial DB latency — makes the cache benefit unmistakably visible
    private static readonly TimeSpan DbDelay = TimeSpan.FromMilliseconds(500);

    // ── Overview ──────────────────────────────────────────────────────────────

    /// <summary>Returns the demo playbook — all endpoints and what they showcase.</summary>
    [HttpGet]
    [SwaggerOperation(Summary = "Demo playbook — lists all demo endpoints")]
    public IActionResult Playbook() => Ok(new
    {
        description = "Call each endpoint twice. First call hits the DB (~500ms). Second call is served from cache (<5ms).",
        demos = new[]
        {
            new { step = 1, name = "Memory Cache",         method = "GET",  url = "/api/demo/memory/categories",         reset = "DELETE /api/demo/reset/memory" },
            new { step = 2, name = "Redis Cache",          method = "GET",  url = "/api/demo/redis/categories",          reset = "DELETE /api/demo/reset/redis" },
            new { step = 3, name = "Hybrid L1+L2",         method = "GET",  url = "/api/demo/hybrid/layers",             reset = "DELETE /api/demo/reset/hybrid" },
            new { step = 4, name = "Stampede Protection",  method = "POST", url = "/api/demo/hybrid/stampede?concurrency=10", reset = "(auto-resets each call)" },
            new { step = 5, name = "Fail-Safe",            method = "GET",  url = "/api/demo/hybrid/failsafe",           reset = "Add ?simulateFailure=true after first call" },
            new { step = 6, name = "Eager Refresh",        method = "GET",  url = "/api/demo/hybrid/eager-refresh",      reset = "Wait 24 s then call again, watch the logs" },
            new { step = 7, name = "Stats",                method = "GET",  url = "/api/demo/stats",                     reset = "N/A" },
        }
    });

    // ── 1. Memory Cache ───────────────────────────────────────────────────────

    /// <summary>
    /// [STEP 1 — MEMORY CACHE]
    /// First call → DB (~500 ms). Every subsequent call → L1 memory (&lt;2 ms).
    /// Use DELETE /api/demo/reset/memory to force a miss again.
    /// </summary>
    [HttpGet("memory/categories")]
    [SwaggerOperation(Summary = "Memory Cache — HIT vs MISS (IMemoryCache)")]
    public async Task<IActionResult> MemoryDemo(CancellationToken ct)
    {
        const string key = "demo:memory:categories";
        var dbCalled = false;

        var sw = Stopwatch.StartNew();
        var data = await memoryCacheService.GetOrSetAsync(
            key,
            factory: async token =>
            {
                dbCalled = true;
                logger.LogWarning(">>> [MEMORY] MISS — hitting database ({Delay} ms simulated delay)", DbDelay.TotalMilliseconds);
                await Task.Delay(DbDelay, token);
                return await dropdownRepository.GetCategoriesAsync(token);
            },
            options: new CacheEntryOptions { AbsoluteExpiration = TimeSpan.FromMinutes(5) },
            ct: ct);
        sw.Stop();

        var source = dbCalled ? "Database" : "L1 Memory";
        logger.LogInformation(">>> [MEMORY] {Source} — {Elapsed} ms", source, sw.ElapsedMilliseconds);

        return Ok(new
        {
            data,
            diagnostics = new
            {
                strategy    = "L1 — In-Process Memory (IMemoryCache)",
                source,
                isHit       = !dbCalled,
                elapsedMs   = sw.ElapsedMilliseconds,
                ttl         = "5 minutes",
                cacheKey    = key,
                explanation = dbCalled
                    ? $"MISS — DB queried with {DbDelay.TotalMilliseconds} ms simulated latency. Data now cached in L1 memory."
                    : $"HIT — served from in-process memory in {sw.ElapsedMilliseconds} ms. Zero network overhead.",
                nextStep    = dbCalled
                    ? "Call this endpoint again to see a sub-2 ms L1 hit."
                    : "Call DELETE /api/demo/reset/memory to evict and demonstrate a miss again."
            }
        });
    }

    // ── 2. Redis (Distributed) Cache ──────────────────────────────────────────

    /// <summary>
    /// [STEP 2 — REDIS CACHE]
    /// First call → DB (~500 ms). Second call → Redis (~2-5 ms).
    /// Data survives app restarts and is shared across all API instances.
    /// </summary>
    [HttpGet("redis/categories")]
    [SwaggerOperation(Summary = "Redis Cache — HIT vs MISS (IDistributedCache + Redis)")]
    public async Task<IActionResult> RedisDemo(CancellationToken ct)
    {
        const string key = "demo:redis:categories";

        // Explicit get-then-set so we can accurately report HIT vs MISS
        var sw = Stopwatch.StartNew();
        var cached = await distributedCacheService.GetAsync<IReadOnlyList<DropdownItem>>(key, ct);
        sw.Stop();

        if (cached is not null)
        {
            logger.LogInformation(">>> [REDIS] HIT — {Elapsed} ms", sw.ElapsedMilliseconds);
            return Ok(new
            {
                data = cached,
                diagnostics = new
                {
                    strategy    = "L2 — Redis Distributed Cache (IDistributedCache)",
                    source      = "L2 Redis",
                    isHit       = true,
                    elapsedMs   = sw.ElapsedMilliseconds,
                    ttl         = "5 minutes",
                    cacheKey    = key,
                    explanation = $"HIT — served from Redis in {sw.ElapsedMilliseconds} ms. Shared across instances, survives restarts.",
                    nextStep    = "Call DELETE /api/demo/reset/redis to evict and demonstrate a miss again."
                }
            });
        }

        // MISS — fetch from DB, write to Redis
        logger.LogWarning(">>> [REDIS] MISS — hitting database ({Delay} ms simulated delay)", DbDelay.TotalMilliseconds);
        sw.Restart();
        await Task.Delay(DbDelay, ct);
        var data = await dropdownRepository.GetCategoriesAsync(ct);
        await distributedCacheService.SetAsync(key, data,
            new CacheEntryOptions { AbsoluteExpiration = TimeSpan.FromMinutes(5) }, ct);
        sw.Stop();

        return Ok(new
        {
            data,
            diagnostics = new
            {
                strategy    = "L2 — Redis Distributed Cache (IDistributedCache)",
                source      = "Database",
                isHit       = false,
                elapsedMs   = sw.ElapsedMilliseconds,
                ttl         = "5 minutes",
                cacheKey    = key,
                explanation = $"MISS — DB queried ({sw.ElapsedMilliseconds} ms). Data now stored in Redis.",
                nextStep    = "Call this endpoint again for a ~2-5 ms Redis HIT."
            }
        });
    }

    // ── 3. Hybrid Cache — L1 + L2 layers ─────────────────────────────────────

    /// <summary>
    /// [STEP 3 — HYBRID CACHE: L1 → L2 → DB]
    /// FusionCache checks L1 (memory) first, then L2 (Redis), then calls the factory.
    /// First call → DB (~500 ms). After that, L1 warms up and responses drop to &lt;2 ms.
    /// To see the L2-only path: set L1 TTL to 15 s, wait 15 s, then call again.
    /// </summary>
    [HttpGet("hybrid/layers")]
    [SwaggerOperation(Summary = "Hybrid Cache — L1 Memory → L2 Redis → Database layers")]
    public async Task<IActionResult> HybridLayersDemo(CancellationToken ct)
    {
        const string key = "demo:hybrid:layers";
        var dbCalled = false;

        var sw = Stopwatch.StartNew();
        var data = await hybridCacheService.GetOrSetAsync<IReadOnlyList<DropdownItem>>(
            key,
            factory: async token =>
            {
                dbCalled = true;
                logger.LogWarning(">>> [HYBRID] Both L1 and L2 MISS — hitting database");
                await Task.Delay(DbDelay, token);
                return await dropdownRepository.GetCategoriesAsync(token);
            },
            options: new CacheEntryOptions
            {
                AbsoluteExpiration = TimeSpan.FromSeconds(15),  // L1 TTL = 15s
                FailSafeDuration   = TimeSpan.FromHours(2),
                FactoryTimeout     = TimeSpan.FromSeconds(10),
            },
            ct: ct);
        sw.Stop();

        // Infer source: DB=factory was called | L1=<5ms | L2=5-200ms
        string source;
        if (dbCalled)                              source = "Database";
        else if (sw.ElapsedMilliseconds < 5)       source = "L1 Memory";
        else                                       source = "L2 Redis";

        logger.LogInformation(">>> [HYBRID] Source={Source} — {Elapsed} ms", source, sw.ElapsedMilliseconds);

        return Ok(new
        {
            data,
            diagnostics = new
            {
                strategy    = "Hybrid — FusionCache (L1 Memory + L2 Redis + Backplane)",
                source,
                isHit       = !dbCalled,
                l1Hit       = source == "L1 Memory",
                l2Hit       = source == "L2 Redis",
                dbCalled,
                elapsedMs   = sw.ElapsedMilliseconds,
                l1TtlSeconds = 15,
                l2TtlSeconds = 30,  // L2 = 2× L1 (see HybridCacheService)
                cacheKey    = key,
                explanation = source switch
                {
                    "L1 Memory" => $"L1 HIT — sub-millisecond. No Redis, no network, no DB. ({sw.ElapsedMilliseconds} ms)",
                    "L2 Redis"  => $"L1 was cold. L2 (Redis) had the data. L1 is now warm — next call will be L1 hit. ({sw.ElapsedMilliseconds} ms)",
                    _           => $"Both L1 and L2 were empty. DB called ({sw.ElapsedMilliseconds} ms). Now stored in both layers."
                },
                howToSeeEachLayer = new[]
                {
                    "DB path    → DELETE /api/demo/reset/hybrid (clears L1+L2), then call this endpoint",
                    "L2 path    → Wait 15 s (L1 expires, L2 still valid for 30 s), then call this endpoint",
                    "L1 path    → Call this endpoint within 15 s of the previous call"
                }
            }
        });
    }

    // ── 4. Stampede Protection ────────────────────────────────────────────────

    /// <summary>
    /// [STEP 4 — STAMPEDE PROTECTION]
    /// Fires N concurrent requests at an empty cache key simultaneously.
    /// FusionCache collapses them into exactly ONE DB call. All others wait and reuse the result.
    /// Without protection, all N would hammer the DB at the same time (thundering herd).
    /// </summary>
    [HttpPost("hybrid/stampede")]
    [SwaggerOperation(Summary = "Stampede Protection — N concurrent requests → 1 DB call")]
    public async Task<IActionResult> StampedeDemo([FromQuery] int concurrency = 10, CancellationToken ct = default)
    {
        const string key = "demo:stampede";
        await hybridCacheService.RemoveAsync(key, ct); // always start cold

        var dbCallCount = 0;
        var sw = Stopwatch.StartNew();

        logger.LogWarning(">>> [STAMPEDE] Firing {N} concurrent requests at empty key...", concurrency);

        await Task.WhenAll(Enumerable.Range(0, concurrency).Select(_ =>
            hybridCacheService.GetOrSetAsync<IReadOnlyList<DropdownItem>>(
                key,
                factory: async token =>
                {
                    var n = Interlocked.Increment(ref dbCallCount);
                    logger.LogWarning(">>> [STAMPEDE] Factory #{N} called — ideally this is 1", n);
                    await Task.Delay(200, token); // 200 ms simulated DB
                    return await dropdownRepository.GetCategoriesAsync(token);
                },
                options: new CacheEntryOptions { AbsoluteExpiration = TimeSpan.FromMinutes(1) },
                ct: ct)));

        sw.Stop();

        return Ok(new
        {
            scenario           = "Stampede Protection",
            concurrentRequests = concurrency,
            dbCallsMade        = dbCallCount,
            elapsedMs          = sw.ElapsedMilliseconds,
            success            = dbCallCount == 1,
            explanation        = $"{concurrency} requests hit the cache simultaneously while it was empty. " +
                                 $"FusionCache allowed {dbCallCount} DB call(s). All others waited and reused the result.",
            benefit            = dbCallCount == 1
                ? $"Without stampede protection: {concurrency} × 200 ms = {concurrency * 200} ms of DB load. " +
                  $"With protection: just 1 × 200 ms = 200 ms. {concurrency - 1} requests saved."
                : "Multiple DB calls detected — check FusionCache configuration.",
            verdict            = dbCallCount == 1 ? "PASS — stampede protection working" : "FAIL — investigate configuration"
        });
    }

    // ── 5. Fail-Safe ──────────────────────────────────────────────────────────

    /// <summary>
    /// [STEP 5 — FAIL-SAFE]
    /// Seed the cache first (call without ?simulateFailure).
    /// Then call with ?simulateFailure=true — the factory throws, but FusionCache
    /// returns the STALE cached value instead of crashing with a 500 error.
    /// </summary>
    [HttpGet("hybrid/failsafe")]
    [SwaggerOperation(Summary = "Fail-Safe — stale data served when DB is down (set ?simulateFailure=true after seeding)")]
    public async Task<IActionResult> FailSafeDemo([FromQuery] bool simulateFailure = false, CancellationToken ct = default)
    {
        const string key = "demo:failsafe";

        // Expire the entry so the factory is triggered on the next call
        if (simulateFailure)
            await hybridCacheService.ExpireAsync(key, ct);

        var factoryCalled = false;

        try
        {
            var data = await hybridCacheService.GetOrSetAsync<IReadOnlyList<DropdownItem>>(
                key,
                factory: async token =>
                {
                    factoryCalled = true;
                    if (simulateFailure)
                    {
                        logger.LogError(">>> [FAILSAFE] Simulating DB failure — throwing exception!");
                        throw new InvalidOperationException("Database connection refused — simulated outage.");
                    }
                    logger.LogInformation(">>> [FAILSAFE] Fetching fresh data from DB");
                    await Task.Delay(200, token);
                    return await dropdownRepository.GetCategoriesAsync(token);
                },
                options: new CacheEntryOptions
                {
                    AbsoluteExpiration = TimeSpan.FromMinutes(5),
                    FailSafeDuration   = TimeSpan.FromHours(2),  // serve stale for up to 2h on failure
                    FactoryTimeout     = TimeSpan.FromSeconds(5),
                },
                ct: ct);

            var failSafeActivated = simulateFailure && factoryCalled;

            logger.LogInformation(">>> [FAILSAFE] Source={Source} FailSafe={Activated}",
                failSafeActivated ? "Stale/FailSafe" : factoryCalled ? "Database" : "Cache",
                failSafeActivated);

            return Ok(new
            {
                data,
                diagnostics = new
                {
                    scenario         = "Fail-Safe",
                    simulateFailure,
                    factoryCalled,
                    failSafeActivated,
                    source           = failSafeActivated ? "Stale Cache (Fail-Safe)" : factoryCalled ? "Database" : "Cache",
                    explanation      = failSafeActivated
                        ? "DB threw an exception. FusionCache caught it and returned STALE data instead of crashing. Zero downtime, no HTTP 500."
                        : !factoryCalled
                            ? "Cache HIT — data served without touching the DB."
                            : "DB responded normally. Fresh data now cached.",
                    nextStep         = !simulateFailure
                        ? "Cache is now seeded. Call again with ?simulateFailure=true to simulate a DB outage."
                        : "Fail-safe worked! Remove ?simulateFailure=true to restore normal operation."
                }
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new
            {
                error      = "Fail-safe could not activate — no stale data in cache yet.",
                resolution = "Call GET /api/demo/hybrid/failsafe (without simulateFailure) first to seed the cache, then retry with ?simulateFailure=true",
                detail     = ex.Message
            });
        }
    }

    // ── 6. Eager Refresh ──────────────────────────────────────────────────────

    /// <summary>
    /// [STEP 6 — EAGER REFRESH]
    /// TTL = 30 s. When 6 s remain (80 % consumed), FusionCache fires a background refresh.
    /// The current request always returns instantly from cache — no user ever waits for the refresh.
    ///
    /// Demo steps: call once to seed → wait 24 s → call again → response is instant
    /// but watch the console — the factory fires in the background.
    /// </summary>
    [HttpGet("hybrid/eager-refresh")]
    [SwaggerOperation(Summary = "Eager Refresh — background proactive refresh before TTL expires (TTL=30s, threshold=24s)")]
    public async Task<IActionResult> EagerRefreshDemo(CancellationToken ct)
    {
        const string key = "demo:eager";
        var dbCalled = false;

        var sw = Stopwatch.StartNew();
        var data = await hybridCacheService.GetOrSetAsync<IReadOnlyList<DropdownItem>>(
            key,
            factory: async token =>
            {
                dbCalled = true;
                logger.LogWarning(">>> [EAGER] Factory called at {Time:HH:mm:ss.fff} — background refresh!", DateTime.Now);
                await Task.Delay(200, token);
                return await dropdownRepository.GetCategoriesAsync(token);
            },
            options: new CacheEntryOptions
            {
                AbsoluteExpiration    = TimeSpan.FromSeconds(30),
                EagerRefreshThreshold = TimeSpan.FromSeconds(24), // refresh when 6 s (20 %) remain
                FailSafeDuration      = TimeSpan.FromMinutes(5),
                FactoryTimeout        = TimeSpan.FromSeconds(5),
            },
            ct: ct);
        sw.Stop();

        return Ok(new
        {
            data,
            diagnostics = new
            {
                scenario              = "Eager Refresh",
                source                = dbCalled ? "Database" : "Cache",
                isHit                 = !dbCalled,
                elapsedMs             = sw.ElapsedMilliseconds,
                ttlSeconds            = 30,
                eagerRefreshThreshold = "When 6 s remain (80 % of TTL consumed)",
                explanation           = dbCalled
                    ? $"Cache was empty. DB queried in {sw.ElapsedMilliseconds} ms. Now cached for 30 s."
                    : $"Cache HIT in {sw.ElapsedMilliseconds} ms. FusionCache is monitoring TTL in the background.",
                demoScript = new[]
                {
                    "Step 1 — call GET /api/demo/hybrid/eager-refresh  (seeds the cache)",
                    "Step 2 — wait 24 seconds",
                    "Step 3 — call GET /api/demo/hybrid/eager-refresh  again",
                    "         → response is instant (still from cache)",
                    "         → check the console: factory fired IN THE BACKGROUND",
                    "Step 4 — call a third time: still instant, refresh already done"
                }
            }
        });
    }

    // ── 7. Cache Statistics ───────────────────────────────────────────────────

    /// <summary>[STEP 7 — STATS] Memory cache hit/miss counters for the current process lifetime.</summary>
    [HttpGet("stats")]
    [SwaggerOperation(Summary = "Cache Statistics — hits, misses, hit ratio")]
    public IActionResult Stats()
    {
        var s = memoryCacheService.GetStatistics();
        return Ok(new
        {
            memoryCache = new
            {
                s.CacheType,
                s.Hits,
                s.Misses,
                s.Errors,
                hitRatio      = $"{s.HitRatio:F1}%",
                totalRequests = s.Hits + s.Misses,
                interpretation = s.HitRatio switch
                {
                    >= 90 => "Excellent — cache is doing its job perfectly.",
                    >= 70 => "Good — most requests are served from cache.",
                    >= 50 => "Moderate — consider warming the cache on startup.",
                    _     => "Low — cache may be too small, TTL too short, or key scatter is high."
                }
            }
        });
    }

    // ── Reset / Eviction helpers ──────────────────────────────────────────────

    /// <summary>Evicts the memory demo key — next call will hit the DB.</summary>
    [HttpDelete("reset/memory")]
    [SwaggerOperation(Summary = "Reset: evict L1 memory demo key")]
    public IActionResult ResetMemory()
    {
        memoryCacheService.Remove("demo:memory:categories");
        return Ok(new { cleared = "demo:memory:categories", effect = "Next GET /api/demo/memory/categories will fetch from DB." });
    }

    /// <summary>Evicts the Redis demo key — next call will hit the DB.</summary>
    [HttpDelete("reset/redis")]
    [SwaggerOperation(Summary = "Reset: evict L2 Redis demo key")]
    public async Task<IActionResult> ResetRedis(CancellationToken ct)
    {
        await distributedCacheService.RemoveAsync("demo:redis:categories", ct);
        return Ok(new { cleared = "demo:redis:categories", effect = "Next GET /api/demo/redis/categories will fetch from DB." });
    }

    /// <summary>Evicts the hybrid demo key from both L1 and L2 via the backplane — next call will hit the DB.</summary>
    [HttpDelete("reset/hybrid")]
    [SwaggerOperation(Summary = "Reset: evict hybrid demo key from L1 + L2")]
    public async Task<IActionResult> ResetHybrid(CancellationToken ct)
    {
        await hybridCacheService.RemoveAsync("demo:hybrid:layers", ct);
        return Ok(new
        {
            cleared = "demo:hybrid:layers",
            l1Cleared = true,
            l2Cleared = true,
            effect    = "Next GET /api/demo/hybrid/layers will fetch from DB (~500 ms)."
        });
    }
}
