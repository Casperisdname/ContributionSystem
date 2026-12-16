using ContributionSystem.Api.Domain;

namespace ContributionSystem.Api.Dtos;

public class AddVoluntaryContributionRequest
{
    public decimal Amount { get; set; }
}

public record ContributionResponse(
    Guid Id, Guid MemberId, string Type, decimal Amount, string ContributionMonth, string Status)
{
    public static ContributionResponse From(Contribution c) =>
        new(c.Id, c.MemberId, c.Type.ToString(), c.Amount, c.ContributionMonth, c.Status.ToString());
}