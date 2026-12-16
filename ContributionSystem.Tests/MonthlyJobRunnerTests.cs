using ContributionSystem.Api.Domain;
using ContributionSystem.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ContributionSystem.Tests;

public class MonthlyJobRunnerTests
{
    private static readonly DateTimeOffset FirstOfMonth = new(2026, 12, 1, 6, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset MidMonth = new(2026, 12, 16, 6, 0, 0, TimeSpan.Zero);

    // A stand-in contribution service so we can force failures
    private sealed class FakeContributionService(Func<MonthlyRunSummary> behavior) : IContributionService
    {
        public Task<Contribution> AddVoluntaryAsync(Guid memberId, decimal amount) =>
            throw new NotImplementedException();

        public Task<MonthlyRunSummary> ProcessMonthlyAsync(string month) =>
            Task.FromResult(behavior());
    }

    private static MonthlyJobRunner CreateRunner(TestDb db, IContributionService service, DateTimeOffset now) =>
        new(db.Context, service, new FixedTimeProvider(now), NullLogger<MonthlyJobRunner>.Instance);

    private static ContributionService RealService(TestDb db, DateTimeOffset now) =>
        new(db.Context, Options.Create(new ContributionOptions()),
            new FixedTimeProvider(now), NullLogger<ContributionService>.Instance);

    private static async Task SeedActiveMembers(TestDb db, int count)
    {
        for (var i = 0; i < count; i++)
        {
            db.Context.Members.Add(new Member
            {
                FullName = $"Member {i}",
                Email = $"{Guid.NewGuid()}@example.com",
                DateOfBirth = new DateOnly(1990, 1, 1),
                MonthlySalary = 200_000m,
                EmploymentStartDate = new DateOnly(2020, 1, 6)
            });
        }
        await db.Context.SaveChangesAsync();
    }

    [Fact]
    public async Task RunNow_creates_contributions_and_records_a_successful_job_run()
    {
        using var db = new TestDb();
        await SeedActiveMembers(db, 2);
        var runner = CreateRunner(db, RealService(db, MidMonth), MidMonth);

        var summary = await runner.RunNowAsync();

        Assert.Equal(2, summary.Processed);
        Assert.Equal(2, await db.Context.Contributions.CountAsync());

        var run = await db.Context.JobRuns.SingleAsync();
        Assert.Equal(MonthlyJobRunner.JobName, run.JobName);
        Assert.Equal(JobStatus.Success, run.Status);
        Assert.NotNull(run.FinishedAt);
    }

    [Fact]
    public async Task RunNow_marks_job_as_partial_failure_when_some_members_fail()
    {
        using var db = new TestDb();
        var service = new FakeContributionService(() => new MonthlyRunSummary("2026-12", 1, 0, 1));
        var runner = CreateRunner(db, service, MidMonth);

        await runner.RunNowAsync();

        var run = await db.Context.JobRuns.SingleAsync();
        Assert.Equal(JobStatus.PartialFailure, run.Status);
    }

    [Fact]
    public async Task RunNow_records_a_failed_job_and_rethrows_when_processing_crashes()
    {
        using var db = new TestDb();
        var service = new FakeContributionService(() => throw new InvalidOperationException("boom"));
        var runner = CreateRunner(db, service, MidMonth);

        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunNowAsync());

        var run = await db.Context.JobRuns.SingleAsync();
        Assert.Equal(JobStatus.Failed, run.Status);
        Assert.Equal("boom", run.ErrorMessage);
        Assert.NotNull(run.FinishedAt);
    }

    [Fact]
    public async Task Scheduled_run_does_nothing_when_it_is_not_the_first_of_the_month()
    {
        using var db = new TestDb();
        await SeedActiveMembers(db, 2);
        var runner = CreateRunner(db, RealService(db, MidMonth), MidMonth);

        var summary = await runner.RunScheduledAsync();

        Assert.Null(summary);
        Assert.Empty(await db.Context.JobRuns.ToListAsync());
        Assert.Empty(await db.Context.Contributions.ToListAsync());
    }

    [Fact]
    public async Task Scheduled_run_processes_members_on_the_first_of_the_month()
    {
        using var db = new TestDb();
        await SeedActiveMembers(db, 2);
        var runner = CreateRunner(db, RealService(db, FirstOfMonth), FirstOfMonth);

        var summary = await runner.RunScheduledAsync();

        Assert.NotNull(summary);
        Assert.Equal(2, summary!.Processed);
        Assert.Single(await db.Context.JobRuns.ToListAsync());
    }

    [Fact]
    public async Task Scheduled_run_only_happens_once_per_month()
    {
        using var db = new TestDb();
        await SeedActiveMembers(db, 2);
        var runner = CreateRunner(db, RealService(db, FirstOfMonth), FirstOfMonth);

        await runner.RunScheduledAsync();
        var second = await runner.RunScheduledAsync(); // the hourly timer ticks again

        Assert.Null(second);
        Assert.Single(await db.Context.JobRuns.ToListAsync());
    }
}