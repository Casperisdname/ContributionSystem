using Microsoft.Extensions.Options;

namespace ContributionSystem.Api.Services;

public class BenefitCalculator(IOptions<BenefitOptions> options)
{
    // Basic benefit = total contributions + (total x rate x years of service)
    public decimal Calculate(decimal totalContributions, int yearsOfService)
    {
        var bonus = totalContributions * options.Value.BonusRatePerYear * yearsOfService;
        return Math.Round(totalContributions + bonus, 2);
    }
}