namespace ContributionSystem.Api.Services;

public class BenefitOptions
{
    public const string SectionName = "Benefit";

    // Years of service needed (unless the member has exited)
    public int MinimumYearsOfService { get; set; } = 5;

    // Bonus added per year of service, as a fraction (0.02 = 2%)
    public decimal BonusRatePerYear { get; set; } = 0.02m;
}