using ContributionSystem.Api.Domain;
using ContributionSystem.Api.Exceptions;
using ContributionSystem.Api.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace ContributionSystem.Tests;

public class EligibilityServiceTests
{
    // "Today" is frozen at 16 Dec 2026
    private static readonly DateTimeOffset Today = new(2026, 12, 16, 0, 0, 0, TimeSpan.Zero);

    private static EligibilityService CreateService(TestDb db)
    {
        var options = Options.Create(new BenefitOptions()); // 5 years, 2%
        return new EligibilityService(
            db.Context, new BenefitCalculator(options), options, new FixedTimeProvider(Today));
    }

    private static async Task<Member> SeedMember(
        TestDb db,
        DateOnly start,
        EmploymentStatus status = EmploymentStatus.Active,
        DateOnly? end = null,
        bool verifiedDocs = true)
    {
        var member = new Member
        {
            FullName = "Ayo Adeyemi",
            Email = $"{Guid.NewGuid()}@example.com",
            DateOfBirth = new DateOnly(1985, 5, 20),
            MonthlySalary = 250_000m,
            EmploymentStartDate = start,
            EmploymentStatus = status,
            EmploymentEndDate = end
        };
        member.Documents.Add(new Document { DocType = DocumentType.Id, IsVerified = verifiedDocs });
        member.Documents.Add(new Document { DocType = DocumentType.EmploymentRecord, IsVerified = verifiedDocs });
        member.Contributions.Add(new Contribution
        {
            Type = ContributionType.Monthly, Amount = 60_000m, ContributionMonth = "2026-01"
        });
        member.Contributions.Add(new Contribution
        {
            Type = ContributionType.Voluntary, Amount = 40_000m, ContributionMonth = "2026-02"
        });
        db.Context.Members.Add(member);
        await db.Context.SaveChangesAsync();
        return member;
    }

    [Fact]
    public async Task Unknown_member_throws_not_found()
    {
        using var db = new TestDb();
        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateService(db).ClaimBenefitAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Active_member_with_too_little_service_is_rejected()
    {
        using var db = new TestDb();
        var member = await SeedMember(db, new DateOnly(2024, 6, 1)); // 2 years

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService(db).ClaimBenefitAsync(member.Id));
    }

    [Fact]
    public async Task Missing_documents_are_rejected()
    {
        using var db = new TestDb();
        var member = await SeedMember(db, new DateOnly(2020, 6, 1), verifiedDocs: false);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateService(db).ClaimBenefitAsync(member.Id));
    }

    [Fact]
    public async Task Member_with_enough_service_and_documents_is_approved()
    {
        using var db = new TestDb();
        var member = await SeedMember(db, new DateOnly(2020, 6, 1)); // 6 years

        var claim = await CreateService(db).ClaimBenefitAsync(member.Id);

        // 100,000 + (100,000 x 2% x 6) = 112,000
        Assert.Equal(ClaimStatus.Approved, claim.Status);
        Assert.Equal(112_000m, claim.Amount);
    }

    [Fact]
    public async Task Exited_member_is_eligible_even_with_short_service()
    {
        using var db = new TestDb();
        var member = await SeedMember(
            db, new DateOnly(2025, 6, 1), EmploymentStatus.Exited, new DateOnly(2026, 6, 1)); // 1 year

        var claim = await CreateService(db).ClaimBenefitAsync(member.Id);

        // 100,000 + (100,000 x 2% x 1) = 102,000
        Assert.Equal(102_000m, claim.Amount);
    }

    [Fact]
    public async Task Second_claim_after_approval_is_rejected()
    {
        using var db = new TestDb();
        var member = await SeedMember(db, new DateOnly(2020, 6, 1));
        var service = CreateService(db);
        await service.ClaimBenefitAsync(member.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => service.ClaimBenefitAsync(member.Id));
    }
}