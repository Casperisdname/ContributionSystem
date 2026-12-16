using ContributionSystem.Api.Services;

namespace ContributionSystem.Api.Jobs;

// Background worker: wakes up every hour, and the runner decides whether a monthly run is due
public class MonthlyContributionJob(
    IServiceScopeFactory scopeFactory,
    ILogger<MonthlyContributionJob> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CheckInterval);

        do
        {
            try
            {
                // A fresh scope per tick, because the DbContext is scoped (per unit of work)
                using var scope = scopeFactory.CreateScope();
                var runner = scope.ServiceProvider.GetRequiredService<IMonthlyJobRunner>();
                await runner.RunScheduledAsync();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The runner already recorded the failure in JobRun. Never let the loop die.
                logger.LogError(ex, "Scheduled monthly job failed; will retry on the next tick");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}