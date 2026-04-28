using CachingPOC.Infrastructure.Data;
using CachingPOC.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;

// ──────────────────────────────────────────────────────────────────────────────
// Bootstrap Serilog early so startup errors are captured
// ──────────────────────────────────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ── Logging ───────────────────────────────────────────────────────────────
    builder.Host.UseSerilog((ctx, services, loggerConfig) =>
        loggerConfig
            .ReadFrom.Configuration(ctx.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .WriteTo.Console());

    // ── CORS (allow React dev server) ────────────────────────────────────────
    builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
        p.WithOrigins("http://localhost:5173").AllowAnyMethod().AllowAnyHeader()));

    // ── Infrastructure (EF Core + all caching layers) ─────────────────────────
    builder.Services.AddInfrastructure(builder.Configuration);

    // ── API ───────────────────────────────────────────────────────────────────
    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(opts =>
    {
        opts.SwaggerDoc("v1", new()
        {
            Title       = "CachingPOC API",
            Version     = "v1",
            Description = "POC demonstrating Memory, Distributed (Redis), and Hybrid (FusionCache) caching strategies.",
        });
        opts.EnableAnnotations();

        // Include XML comments if generated
        var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath)) opts.IncludeXmlComments(xmlPath);
    });

    // ── Health checks ─────────────────────────────────────────────────────────
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<AppDbContext>("sqlserver")
        .AddRedis(
            builder.Configuration.GetConnectionString("Redis")!,
            name: "redis");

    var app = builder.Build();

    // ── Middleware pipeline ───────────────────────────────────────────────────
    app.UseCors();
    app.UseSerilogRequestLogging(opts =>
    {
        opts.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
            diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
        };
    });

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(opts =>
        {
            opts.SwaggerEndpoint("/swagger/v1/swagger.json", "CachingPOC v1");
            opts.RoutePrefix = string.Empty; // serve at root
            opts.DisplayRequestDuration();
        });
    }

    app.UseHttpsRedirection();
    app.MapControllers();
    app.MapHealthChecks("/health");

    // ── Auto-migrate and seed on startup (dev only) ───────────────────────────
    if (app.Environment.IsDevelopment())
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        Log.Information("Database migrations applied successfully");
    }

    Log.Information("CachingPOC API started. Open https://localhost:{Port} for Swagger UI",
        builder.Configuration["ASPNETCORE_URLS"]?.Split(';').FirstOrDefault()?.Split(':').Last() ?? "7001");

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    await Log.CloseAndFlushAsync();
}
