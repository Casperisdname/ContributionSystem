using ContributionSystem.Api.Domain;
using ContributionSystem.Api.Dtos;
using ContributionSystem.Api.Exceptions;
using ContributionSystem.Api.Services;
using Xunit;

namespace ContributionSystem.Tests;

public class MemberExitTests
{
    private static Task<Member> Register(MemberService service) =>
        service.RegisterAsync(new RegisterMemberRequest
        {
            FullName = "Ayo Adeyemi",
            Email = "ayo@example.com",
            DateOfBirth = new DateOnly(1995, 5, 20),
            MonthlySalary = 250_000m,
            EmploymentStartDate = new DateOnly(2020, 1, 6)
        });

    [Fact]
    public async Task Exit_sets_status_and_end_date()
    {
        using var db = new TestDb();
        var service = new MemberService(db.Context);
        var member = await Register(service);

        var exited = await service.ExitAsync(member.Id, new DateOnly(2026, 6, 30));

        Assert.Equal(EmploymentStatus.Exited, exited.EmploymentStatus);
        Assert.Equal(new DateOnly(2026, 6, 30), exited.EmploymentEndDate);
    }

    [Fact]
    public async Task Exit_before_start_date_throws()
    {
        using var db = new TestDb();
        var service = new MemberService(db.Context);
        var member = await Register(service);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => service.ExitAsync(member.Id, new DateOnly(2019, 1, 1)));
    }
}