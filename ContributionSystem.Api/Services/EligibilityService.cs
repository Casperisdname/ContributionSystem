using ContributionSystem.Api.Data;
using ContributionSystem.Api.Domain;
using ContributionSystem.Api.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ContributionSystem.Api.Services;

public interface IEligibilityService
{
    Task<BenefitClaim> ClaimBenefitAsync(Guid memberId);
}

public class EligibilityService(
    AppDbContext db,
    BenefitCalculator calculator,
    IOptions<BenefitOptions> options,
    TimeProvider timeProvider) : IEligibilityService
{
    private static readonly DocumentType[] RequiredDocuments =
        [DocumentType.Id, DocumentType.EmploymentRecord];

    public async Task<BenefitClaim> ClaimBenefitAsync(Guid memberId)
    {
        // 1. Member must be registered
        var member = await db.Members
            .Include(m => m.Documents)
            .FirstOrDefaultAsync(m => m.Id == memberId)
            ?? throw new NotFoundException($"Member {memberId} was not found.");

        if (await db.BenefitClaims.AnyAsync(c => c.MemberId == memberId && c.Status == ClaimStatus.Approved))
            throw new BusinessRuleException("A benefit has already been approved for this member.");

        // 2. Enough years of service OR no longer employed
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var years = DateMath.WholeYearsBetween(member.EmploymentStartDate, member.EmploymentEndDate ?? today);
        var hasExited = member.EmploymentStatus == EmploymentStatus.Exited;

        if (!hasExited && years < options.Value.MinimumYearsOfService)
            throw new BusinessRuleException(
                $"Not eligible: {options.Value.MinimumYearsOfService} years of service required, member has {years}.");

        // 3. Required documents must be present and verified
        foreach (var required in RequiredDocuments)
        {
            if (!member.Documents.Any(d => d.DocType == required && d.IsVerified))
                throw new BusinessRuleException($"Not eligible: verified {required} document is missing.");
        }

        // 4. Calculate and save. Sum in memory because SQLite cannot SUM decimals in SQL.
        var amounts = await db.Contributions
            .Where(c => c.MemberId == memberId && c.Status == ContributionStatus.Processed)
            .Select(c => c.Amount)
            .ToListAsync();

        var claim = new BenefitClaim
        {
            MemberId = memberId,
            Amount = calculator.Calculate(amounts.Sum(), years),
            Status = ClaimStatus.Approved
        };

        db.BenefitClaims.Add(claim);
        await db.SaveChangesAsync();
        return claim;
    }
}