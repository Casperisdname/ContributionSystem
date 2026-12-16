namespace ContributionSystem.Api.Dtos;

public class RegisterMemberRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public decimal MonthlySalary { get; set; }
    public DateOnly EmploymentStartDate { get; set; }
}