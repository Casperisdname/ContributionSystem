namespace ContributionSystem.Api.Services;

public class ContributionOptions
{
    public const string SectionName = "Contribution";

    // Monthly contribution = salary x this rate (0.05 = 5%)
    public decimal MonthlySalaryRate { get; set; } = 0.05m;

    // Smallest voluntary contribution accepted
    public decimal MinimumVoluntaryAmount { get; set; } = 1_000m;
}