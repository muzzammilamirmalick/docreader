using DocReader.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DocReader.Api.Demo;

// Deletes every demo account and everything it uploaded. Real accounts are not touched.
public class DemoReset(AppDbContext db, ILogger<DemoReset> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        string suffix = "@" + DemoAccounts.Domain;
        var demoUserIds = await db.Users
            .Where(u => u.Email != null && u.Email.EndsWith(suffix))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        // Kept files are removed with their documents by the cascade delete.
        await db.Documents.Where(d => demoUserIds.Contains(d.UserId)).ExecuteDeleteAsync(cancellationToken);
        await db.UserSettings.Where(s => demoUserIds.Contains(s.UserId)).ExecuteDeleteAsync(cancellationToken);
        await db.Users.Where(u => demoUserIds.Contains(u.Id)).ExecuteDeleteAsync(cancellationToken);
        await db.SavedResults.Where(r => !r.IsSample).ExecuteDeleteAsync(cancellationToken);

        logger.LogInformation("Demo reset removed {Count} demo accounts", demoUserIds.Count);
    }
}

// Runs the reset once a day at the configured hour.
// On Azure App Service this needs "Always On", or the app may be asleep at that hour.
public class DemoResetService(IServiceScopeFactory scopes, IOptions<DemoOptions> options, ILogger<DemoResetService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeUntilNextReset(DateTime.UtcNow, options.Value.ResetHourUtc), stoppingToken);

            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<DemoReset>().RunAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Try again tomorrow instead of stopping the app.
                logger.LogError(ex, "Demo reset failed");
            }
        }
    }

    public static TimeSpan TimeUntilNextReset(DateTime nowUtc, int resetHourUtc)
    {
        var next = nowUtc.Date.AddHours(resetHourUtc);
        if (next <= nowUtc)
            next = next.AddDays(1);
        return next - nowUtc;
    }
}
