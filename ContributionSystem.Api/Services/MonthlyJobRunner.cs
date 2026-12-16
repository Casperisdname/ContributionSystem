using ContributionSystem.Api.Data;
using ContributionSystem.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ContributionSystem.Api.Services;

public interface IMonthlyJobRunner
{
    // Used by the timer: runs only on the 1st of the month, and only once per month. Returns null if nothing ran.
    Task<MonthlyRunSummary?> RunScheduledAsync();

    // Used by the manual trigger endpoint: runs immediately (safe to repeat, existing contributions are skipped).
    Task<MonthlyRunSummary> RunNowAsync();
}

public class MonthlyJobRunner(
    AppDbContext db,
    IContributionService contributions,
    TimeProvider timeProvider,
    ILogger<MonthlyJobRunner> logger) : IMonthlyJobRunner
{
    public const string JobName = "MonthlyContributions";

    public async Task<MonthlyRunSummary?> RunScheduledAsync()
    {
        var now = timeProvider.GetUtcNow();
        if (now.Day != 1) return null;

        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var alreadyRan = await db.JobRuns.AnyAsync(j =>
            j.JobName == JobName && j.StartedAt >= monthStart && j.Status != JobStatus.Failed);

        return alreadyRan ? null : await RunNowAsync();
    }

    public async Task<MonthlyRunSummary> RunNowAsync()
    {
        var now = timeProvider.GetUtcNow();
        var month = ContributionService.MonthKey(now);

        var run = new JobRun
        {
            JobName = JobName,
            StartedAt = now.UtcDateTime,
            Status = JobStatus.Running
        };
        db.JobRuns.Add(run);
        await db.SaveChangesAsync();

        try
        {
            var summary = await contributions.ProcessMonthlyAsync(month);

            run.Status = summary.Failed > 0 ? JobStatus.PartialFailure : JobStatus.Success;
            run.ErrorMessage = summary.Failed > 0 ? $"{summary.Failed} member(s) failed." : null;
            run.FinishedAt = timeProvider.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync();

            logger.LogInformation(
                "Monthly job {Month}: {Processed} processed, {Skipped} skipped, {Failed} failed",
                month, summary.Processed, summary.Skipped, summary.Failed);
            return summary;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Monthly job {Month} crashed", month);
            run.Status = JobStatus.Failed;
            run.ErrorMessage = ex.Message;
            run.FinishedAt = timeProvider.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync();
            throw;
        }
    }
}