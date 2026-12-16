using ContributionSystem.Api.Dtos;
using ContributionSystem.Api.Services;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace ContributionSystem.Api.Validators;

public class VoluntaryContributionValidator : AbstractValidator<AddVoluntaryContributionRequest>
{
    public VoluntaryContributionValidator(IOptions<ContributionOptions> options)
    {
        var minimum = options.Value.MinimumVoluntaryAmount;

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than zero.")
            .GreaterThanOrEqualTo(minimum).WithMessage($"Minimum voluntary contribution is {minimum:N0}.");
    }
}