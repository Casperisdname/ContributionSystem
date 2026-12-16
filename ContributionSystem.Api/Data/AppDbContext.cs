using ContributionSystem.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ContributionSystem.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Contribution> Contributions => Set<Contribution>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<BenefitClaim> BenefitClaims => Set<BenefitClaim>();
    public DbSet<JobRun> JobRuns => Set<JobRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Member>(e =>
        {
            e.HasKey(m => m.Id);
            e.Property(m => m.FullName).IsRequired().HasMaxLength(150);
            e.Property(m => m.Email).IsRequired().HasMaxLength(254);
            e.Property(m => m.MonthlySalary).HasPrecision(18, 2);
            e.Property(m => m.EmploymentStatus).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(m => m.Email).IsUnique();

            e.HasMany(m => m.Contributions).WithOne(c => c.Member)
                .HasForeignKey(c => c.MemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(m => m.Documents).WithOne(d => d.Member)
                .HasForeignKey(d => d.MemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(m => m.BenefitClaims).WithOne(b => b.Member)
                .HasForeignKey(b => b.MemberId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Contribution>(e =>
        {
            e.Property(c => c.Amount).HasPrecision(18, 2);
            e.Property(c => c.ContributionMonth).IsRequired().HasMaxLength(7);
            e.Property(c => c.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);

            // One MONTHLY contribution per member per month (voluntary ones are unrestricted)
            e.HasIndex(c => new { c.MemberId, c.ContributionMonth })
                .IsUnique()
                .HasFilter("\"Type\" = 'Monthly'");
        });

        modelBuilder.Entity<Document>(e =>
        {
            e.Property(d => d.DocType).HasConversion<string>().HasMaxLength(30);
        });

        modelBuilder.Entity<BenefitClaim>(e =>
        {
            e.Property(b => b.Amount).HasPrecision(18, 2);
            e.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(b => b.RejectionReason).HasMaxLength(500);
        });

        modelBuilder.Entity<JobRun>(e =>
        {
            e.Property(j => j.JobName).IsRequired().HasMaxLength(100);
            e.Property(j => j.Status).HasConversion<string>().HasMaxLength(20);
        });
    }
}