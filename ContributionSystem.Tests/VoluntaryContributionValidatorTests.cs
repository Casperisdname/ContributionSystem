using ContributionSystem.Api.Dtos;
using ContributionSystem.Api.Services;
using ContributionSystem.Api.Validators;
using Microsoft.Extensions.Options;
using Xunit;

namespace ContributionSystem.Tests;

public class VoluntaryContributionValidatorTests
{
    private static VoluntaryContributionValidator Create() =>
        new(Options.Create(new ContributionOptions())); // minimum 1,000

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(999)]
    public void Amount_below_minimum_fails(decimal amount)
    {
        var result = Create().Validate(new AddVoluntaryContributionRequest { Amount = amount });
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Amount_at_minimum_passes()
    {
        var result = Create().Validate(new AddVoluntaryContributionRequest { Amount = 1_000m });
        Assert.True(result.IsValid);
    }
}