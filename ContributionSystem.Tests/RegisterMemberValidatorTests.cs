using ContributionSystem.Api.Dtos;
using ContributionSystem.Api.Validators;
using Xunit;

namespace ContributionSystem.Tests;

public class RegisterMemberValidatorTests
{
    // Freeze "today" so age tests never break as time passes
    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static readonly DateTimeOffset Today =
        new(2026, 12, 16, 0, 0, 0, TimeSpan.Zero);

    private static RegisterMemberValidator CreateValidator() =>
        new(new FixedTimeProvider(Today));

    private static RegisterMemberRequest ValidRequest() => new()
    {
        FullName = "Ayo Adeyemi",
        Email = "ayo@example.com",
        DateOfBirth = new DateOnly(1995, 5, 20),
        MonthlySalary = 250_000m,
        EmploymentStartDate = new DateOnly(2020, 1, 6)
    };

    [Fact]
    public void Valid_request_passes()
    {
        var result = CreateValidator().Validate(ValidRequest());
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Member_younger_than_18_fails()
    {
        var request = ValidRequest();
        request.DateOfBirth = new DateOnly(2015, 1, 1); // age 11

        var result = CreateValidator().Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.DateOfBirth));
    }

    [Fact]
    public void Member_exactly_18_fails_because_rule_is_greater_than_18()
    {
        var request = ValidRequest();
        request.DateOfBirth = new DateOnly(2008, 12, 16); // turns 18 today

        var result = CreateValidator().Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Member_aged_19_passes()
    {
        var request = ValidRequest();
        request.DateOfBirth = new DateOnly(2007, 12, 16); // turns 19 today

        var result = CreateValidator().Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Empty_full_name_fails()
    {
        var request = ValidRequest();
        request.FullName = "";

        var result = CreateValidator().Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Invalid_email_fails()
    {
        var request = ValidRequest();
        request.Email = "not-an-email";

        var result = CreateValidator().Validate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-500)]
    public void Salary_must_be_greater_than_zero(decimal salary)
    {
        var request = ValidRequest();
        request.MonthlySalary = salary;

        var result = CreateValidator().Validate(request);

        Assert.False(result.IsValid);
    }
}