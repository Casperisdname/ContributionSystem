namespace ContributionSystem.Api.Domain;

public class Member
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Email { get; set; } = string.Empty;
    public decimal MonthlySalary { get; set; }
    public EmploymentStatus EmploymentStatus { get; set; } = EmploymentStatus.Active;
    public DateOnly EmploymentStartDate { get; set; }
    public DateOnly? EmploymentEndDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties (the "one member has many ..." side of the ERD)
    public List<Contribution> Contributions { get; set; } = new();
    public List<Document> Documents { get; set; } = new();
    public List<BenefitClaim> BenefitClaims { get; set; } = new();
}

public class Contribution
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MemberId { get; set; }
    public Member? Member { get; set; }
    public ContributionType Type { get; set; }
    public decimal Amount { get; set; }
    public string ContributionMonth { get; set; } = string.Empty; // "yyyy-MM"
    public ContributionStatus Status { get; set; } = ContributionStatus.Processed;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Document
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MemberId { get; set; }
    public Member? Member { get; set; }
    public DocumentType DocType { get; set; }
    public bool IsVerified { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}

public class BenefitClaim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MemberId { get; set; }
    public Member? Member { get; set; }
    public decimal Amount { get; set; }
    public ClaimStatus Status { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
}

public class JobRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string JobName { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? FinishedAt { get; set; }
    public JobStatus Status { get; set; } = JobStatus.Running;
    public string? ErrorMessage { get; set; }
}