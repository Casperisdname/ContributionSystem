using ContributionSystem.Api.Domain;
using ContributionSystem.Api.Exceptions;
using ContributionSystem.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ContributionSystem.Tests;

public class ContributionServiceTests
{
    // "Today" is frozen at 16 Dec 2026, so the current month is "2026-12"
    private static readonly DateTimeOffset Today = new(2026, 12, 16, 0, 0, 0, TimeSpan.Zero);

    private static ContributionService CreateService(TestDb db) => new(
        db.Context,
        Options.Create(new ContributionOptions()), // 5% of salary, minimum voluntary 1,000
        new FixedTimeProvider(Today),
        NullLogger<ContributionService>.Instance);

    private static async Task<Member> SeedMember(
        TestDb db, decimal salary = 200_000m, EmploymentStatus status = EmploymentStatus.Active)
    {
        var member = new Member
        {
            FullName = "Test Member",
            Email = $"{Guid.NewGuid()}@example.com",
            DateOfBirth = new DateOnly(1990, 1, 1),
            MonthlySalary = salary,
            EmploymentStartDate = new DateOnly(2020, 1, 6),
            EmploymentStatus = status
        };
        db.Context.Members.Add(member);
        await db.Context.SaveChangesAsync();
        return member;
    }

    [Fact]
    public async Task Voluntary_contribution_is_saved_for_current_month()
    {
        using var db = new TestDb();
        var member = await SeedMember(db);

        var contribution = await CreateService(db).AddVoluntaryAsync(member.Id, 5_000m);

        Assert.Equal(ContributionType.Voluntary, contribution.Type);
        Assert.Equal(5_000m, contribution.Amount);
        Assert.Equal("2026-12", contribution.ContributionMonth);
    }

    [Fact]
    public async Task Voluntary_contribution_for_unknown_member_throws_not_found()
    {
        using var db = new TestDb();

        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateService(db).AddVoluntaryAsync(Guid.NewGuid(), 5_000m));
    }

    [Fact]
    public async Task Voluntary_contribution_for_exited_member_is_rejected()
    {
        using var db = new TestDb();
        var member = await SeedMember(db, status: EmploymentStatus.Exited);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService(db).AddVoluntaryAsync(member.Id, 5_000m));
    }

    [Fact]
    public async Task Monthly_run_charges_active_members_only()
    {
        using var db = new TestDb();
        await SeedMember(db, salary: 200_000m);
        await SeedMember(db, salary: 100_000m);
        await SeedMember(db, salary: 300_000m, status: EmploymentStatus.Exited);

        var summary = await CreateService(db).ProcessMonthlyAsync("2026-12");

        Assert.Equal(2, summary.Processed);
        Assert.Equal(0, summary.Skipped);
        Assert.Equal(0, summary.Failed);

        var amounts = await db.Context.Contributions.Select(c => c.Amount).ToListAsync();
        Assert.Equal(2, amounts.Count);
        Assert.Contains(10_000m, amounts); // 5% of 200,000
        Assert.Contains(5_000m, amounts);  // 5% of 100,000
    }

    [Fact]
    public async Task Running_the_monthly_job_twice_does_not_duplicate_contributions()
    {
        using var db = new TestDb();
        await SeedMember(db);
        await SeedMember(db);
        var service = CreateService(db);

        await service.ProcessMonthlyAsync("2026-12");
        var second = await service.ProcessMonthlyAsync("2026-12");

        Assert.Equal(0, second.Processed);
        Assert.Equal(2, second.Skipped);
        Assert.Equal(2, await db.Context.Contributions.CountAsync());
    }
}