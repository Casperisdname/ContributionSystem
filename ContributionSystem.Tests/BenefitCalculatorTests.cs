using ContributionSystem.Api.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace ContributionSystem.Tests;

public class BenefitCalculatorTests
{
    private static BenefitCalculator Create() => new(Options.Create(new BenefitOptions()));

    [Fact]
    public void Adds_two_percent_per_year_of_service()
    {
        // 100,000 + (100,000 x 2% x 5) = 110,000
        Assert.Equal(110_000m, Create().Calculate(100_000m, 5));
    }

    [Fact]
    public void Zero_years_returns_contributions_only()
    {
        Assert.Equal(100_000m, Create().Calculate(100_000m, 0));
    }
}