using ContributionSystem.Api.Domain;

namespace ContributionSystem.Api.Dtos;

public class AddDocumentRequest
{
    public DocumentType DocType { get; set; }
}

public class ExitMemberRequest
{
    public DateOnly EndDate { get; set; }
}

public record DocumentResponse(Guid Id, Guid MemberId, string DocType, bool IsVerified)
{
    public static DocumentResponse From(Document d) =>
        new(d.Id, d.MemberId, d.DocType.ToString(), d.IsVerified);
}

public record BenefitClaimResponse(Guid Id, Guid MemberId, decimal Amount, string Status, DateTime CalculatedAt)
{
    public static BenefitClaimResponse From(BenefitClaim c) =>
        new(c.Id, c.MemberId, c.Amount, c.Status.ToString(), c.CalculatedAt);
}