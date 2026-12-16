using ContributionSystem.Api.Dtos;
using FluentValidation;

namespace ContributionSystem.Api.Validators;

public class RegisterMemberValidator : AbstractValidator<RegisterMemberRequest>
{
    // Business rule: member must be OLDER than this age (greater than 18)
    public const int MinimumAge = 18;

    public RegisterMemberValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(150).WithMessage("Full name must not exceed 150 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Email is not valid.");

        RuleFor(x => x.DateOfBirth)
            .NotEqual(default(DateOnly)).WithMessage("Date of birth is required.")
            .Must(dob => CalculateAge(dob, Today(timeProvider)) > MinimumAge)
            .WithMessage($"Member must be older than {MinimumAge}.");

        RuleFor(x => x.MonthlySalary)
            .GreaterThan(0).WithMessage("Monthly salary must be greater than zero.");

        RuleFor(x => x.EmploymentStartDate)
            .NotEqual(default(DateOnly)).WithMessage("Employment start date is required.")
            .Must(date => date <= Today(timeProvider))
            .WithMessage("Employment start date cannot be in the future.");
    }

    private static DateOnly Today(TimeProvider timeProvider) =>
        DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

    private static int CalculateAge(DateOnly dateOfBirth, DateOnly today)
    {
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth > today.AddYears(-age)) age--; // birthday not reached yet this year
        return age;
    }
}