#nullable enable

using DemoCrm.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DemoCrm.Services;

/// <summary>
/// Periodically resets the SQLite demo database so the public live demo returns
/// to a known seeded state without manual intervention.
/// </summary>
public sealed class DailyDatabaseResetService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<DailyDatabaseResetService> _logger;
    private readonly SemaphoreSlim _resetLock = new(1, 1);

    public DailyDatabaseResetService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        IHostEnvironment environment,
        ILogger<DailyDatabaseResetService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!IsEnabled())
        {
            _logger.LogInformation("Daily demo database reset is disabled.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = GetDelayUntilNextReset();
            _logger.LogInformation(
                "Next scheduled demo database reset in {Delay} at {NextResetUtc:O} (UTC).",
                delay,
                DateTimeOffset.UtcNow.Add(delay));

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                await ResetDatabaseAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception)
            {
                // ResetDatabaseAsync already logs the failure; keep the background host alive.
            }
        }
    }

    /// <summary>
    /// Drops and recreates the demo database, then re-runs the seed data.
    /// Safe to call on demand from the admin reset endpoint.
    /// </summary>
    public async Task ResetDatabaseAsync(CancellationToken cancellationToken = default)
    {
        await _resetLock.WaitAsync(cancellationToken);
        try
        {
            _logger.LogInformation("Starting demo database reset...");

            // Release pooled SQLite handles so the database file can be deleted.
            SqliteConnection.ClearAllPools();

            await using var scope = _scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            await dbContext.Database.EnsureDeletedAsync(cancellationToken);
            await dbContext.Database.MigrateAsync(cancellationToken);
            await DbSeeder.SeedAsync(dbContext, cancellationToken, GetAdminInitialPassword());

            _logger.LogInformation("Demo database reset completed successfully.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Demo database reset failed.");
            throw;
        }
        finally
        {
            _resetLock.Release();
        }
    }

    private bool IsEnabled()
        => _configuration.GetValue("DemoReset:Enabled", true);

    private int GetResetHourUtc()
    {
        var hour = _configuration.GetValue("DemoReset:ResetHourUtc", 0);
        return Math.Clamp(hour, 0, 23);
    }

    private TimeSpan GetDelayUntilNextReset()
    {
        var nowUtc = DateTime.UtcNow;
        var resetHourUtc = GetResetHourUtc();
        var nextResetUtc = new DateTime(nowUtc.Year, nowUtc.Month, nowUtc.Day, resetHourUtc, 0, 0, DateTimeKind.Utc);

        if (nowUtc >= nextResetUtc)
        {
            nextResetUtc = nextResetUtc.AddDays(1);
        }

        var delay = nextResetUtc - nowUtc;
        return delay < TimeSpan.FromSeconds(1) ? TimeSpan.FromDays(1) : delay;
    }

    private string? GetAdminInitialPassword()
    {
        var adminInitialPassword = _configuration["ADMIN_INITIAL_PASSWORD"];
        if (string.IsNullOrWhiteSpace(adminInitialPassword) && _environment.IsDevelopment())
        {
            adminInitialPassword = "Admin123!";
        }

        return adminInitialPassword;
    }
}
