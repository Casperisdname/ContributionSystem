using ContributionSystem.Api.Domain;

namespace ContributionSystem.Api.Dtos;

public record MemberResponse(
    Guid Id,
    string FullName,
    string Email,
    DateOnly DateOfBirth,
    decimal MonthlySalary,
    string EmploymentStatus,
    DateOnly EmploymentStartDate)
{
    public static MemberResponse From(Member m) => new(
        m.Id, m.FullName, m.Email, m.DateOfBirth,
        m.MonthlySalary, m.EmploymentStatus.ToString(), m.EmploymentStartDate);
}