using ContributionSystem.Api.Domain;
using ContributionSystem.Api.Dtos;
using ContributionSystem.Api.Exceptions;
using ContributionSystem.Api.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ContributionSystem.Tests;

public class MemberServiceTests
{
    private static RegisterMemberRequest NewRequest(string email = "ayo@example.com") => new()
    {
        FullName = "Ayo Adeyemi",
        Email = email,
        DateOfBirth = new DateOnly(1995, 5, 20),
        MonthlySalary = 250_000m,
        EmploymentStartDate = new DateOnly(2020, 1, 6)
    };

    [Fact]
    public async Task Register_saves_an_active_member()
    {
        using var db = new TestDb();
        var service = new MemberService(db.Context);

        var member = await service.RegisterAsync(NewRequest());

        Assert.Equal(EmploymentStatus.Active, member.EmploymentStatus);
        Assert.Equal(1, await db.Context.Members.CountAsync());
    }

    [Fact]
    public async Task Register_with_duplicate_email_throws()
    {
        using var db = new TestDb();
        var service = new MemberService(db.Context);
        await service.RegisterAsync(NewRequest());

        await Assert.ThrowsAsync<DuplicateMemberException>(
            () => service.RegisterAsync(NewRequest()));
    }

    [Fact]
    public async Task Register_treats_email_as_case_insensitive()
    {
        using var db = new TestDb();
        var service = new MemberService(db.Context);
        await service.RegisterAsync(NewRequest("ayo@example.com"));

        await Assert.ThrowsAsync<DuplicateMemberException>(
            () => service.RegisterAsync(NewRequest("AYO@Example.com")));
    }

    [Fact]
    public async Task GetById_with_unknown_id_throws_not_found()
    {
        using var db = new TestDb();
        var service = new MemberService(db.Context);

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.GetByIdAsync(Guid.NewGuid()));
    }
}