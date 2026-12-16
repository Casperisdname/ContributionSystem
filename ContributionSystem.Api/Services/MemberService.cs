using ContributionSystem.Api.Data;
using ContributionSystem.Api.Domain;
using ContributionSystem.Api.Dtos;
using ContributionSystem.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ContributionSystem.Api.Services;

public interface IMemberService
{
    Task<Member> RegisterAsync(RegisterMemberRequest request);
    Task<Member> GetByIdAsync(Guid id);
    Task<Member> ExitAsync(Guid id, DateOnly endDate);
}

public class MemberService(AppDbContext db) : IMemberService
{
    public async Task<Member> RegisterAsync(RegisterMemberRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Members.AnyAsync(m => m.Email == email))
            throw new DuplicateMemberException(email);

        var member = new Member
        {
            FullName = request.FullName.Trim(),
            Email = email,
            DateOfBirth = request.DateOfBirth,
            MonthlySalary = request.MonthlySalary,
            EmploymentStartDate = request.EmploymentStartDate,
            EmploymentStatus = EmploymentStatus.Active
        };

        db.Members.Add(member);
        await db.SaveChangesAsync();
        return member;
    }

    public async Task<Member> GetByIdAsync(Guid id)
    {
        return await db.Members.FirstOrDefaultAsync(m => m.Id == id)
            ?? throw new NotFoundException($"Member {id} was not found.");
    }

    public async Task<Member> ExitAsync(Guid id, DateOnly endDate)
    {
        var member = await GetByIdAsync(id);

        if (member.EmploymentStatus == EmploymentStatus.Exited)
            throw new BusinessRuleException("Member has already exited.");

        if (endDate < member.EmploymentStartDate)
            throw new BusinessRuleException("End date cannot be before the employment start date.");

        member.EmploymentStatus = EmploymentStatus.Exited;
        member.EmploymentEndDate = endDate;
        await db.SaveChangesAsync();
        return member;
    }
}