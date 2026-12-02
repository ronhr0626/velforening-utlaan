namespace Utlaan.Web.Data;

// Runs once at startup and then every 24 hours; anonymizes old loans if the admin has turned it on
public class RetentionBackgroundService(IServiceScopeFactory scopes, ILogger<RetentionBackgroundService> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                // DbContext is scoped, so each run gets its own scope
                using var scope = scopes.CreateScope();
                var retention = scope.ServiceProvider.GetRequiredService<RetentionService>();
                var settings = await retention.GetSettingsAsync();

                if (settings.AutoAnonymize)
                {
                    var count = await retention.AnonymizeDueAsync();
                    if (count > 0)
                        logger.LogInformation("Anonymized {Count} old loans", count);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Retention job failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
