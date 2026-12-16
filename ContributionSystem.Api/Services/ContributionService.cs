using System.Globalization;
using ContributionSystem.Api.Data;
using ContributionSystem.Api.Domain;
using ContributionSystem.Api.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ContributionSystem.Api.Services;

public record MonthlyRunSummary(string Month, int Processed, int Skipped, int Failed);

public interface IContributionService
{
    Task<Contribution> AddVoluntaryAsync(Guid memberId, decimal amount);
    Task<MonthlyRunSummary> ProcessMonthlyAsync(string month);
}

public class ContributionService(
    AppDbContext db,
    IOptions<ContributionOptions> options,
    TimeProvider timeProvider,
    ILogger<ContributionService> logger) : IContributionService
{
    public static string MonthKey(DateTimeOffset date) =>
        date.UtcDateTime.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    public async Task<Contribution> AddVoluntaryAsync(Guid memberId, decimal amount)
    {
        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == memberId)
            ?? throw new NotFoundException($"Member {memberId} was not found.");

        if (member.EmploymentStatus != EmploymentStatus.Active)
            throw new BusinessRuleException("Only active members can make contributions.");

        var contribution = new Contribution
        {
            MemberId = memberId,
            Type = ContributionType.Voluntary,
            Amount = amount,
            ContributionMonth = MonthKey(timeProvider.GetUtcNow()),
            Status = ContributionStatus.Processed
        };

        db.Contributions.Add(contribution);
        await db.SaveChangesAsync();
        return contribution;
    }

    public async Task<MonthlyRunSummary> ProcessMonthlyAsync(string month)
    {
        var members = await db.Members
            .Where(m => m.EmploymentStatus == EmploymentStatus.Active)
            .ToListAsync();

        // Members who already have a monthly contribution for this month (so we never double-charge)
        var alreadyDone = (await db.Contributions
                .Where(c => c.Type == ContributionType.Monthly && c.ContributionMonth == month)
                .Select(c => c.MemberId)
                .ToListAsync())
            .ToHashSet();

        int processed = 0, skipped = 0, failed = 0;

        foreach (var member in members)
        {
            if (alreadyDone.Contains(member.Id))
            {
                skipped++;
                continue;
            }

            var contribution = new Contribution
            {
                MemberId = member.Id,
                Type = ContributionType.Monthly,
                Amount = Math.Round(member.MonthlySalary * options.Value.MonthlySalaryRate, 2),
                ContributionMonth = month,
                Status = ContributionStatus.Processed
            };

            try
            {
                db.Contributions.Add(contribution);
                await db.SaveChangesAsync();
                processed++;
            }
            catch (Exception ex)
            {
                // One member failing must not stop the rest of the run
                logger.LogError(ex, "Monthly contribution failed for member {MemberId}", member.Id);
                db.Entry(contribution).State = EntityState.Detached;
                failed++;
            }
        }

        return new MonthlyRunSummary(month, processed, skipped, failed);
    }
}