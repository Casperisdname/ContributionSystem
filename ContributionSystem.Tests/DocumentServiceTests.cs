using ContributionSystem.Api.Domain;
using ContributionSystem.Api.Exceptions;
using ContributionSystem.Api.Services;
using Xunit;

namespace ContributionSystem.Tests;

public class DocumentServiceTests
{
    private static async Task<Member> SeedMember(TestDb db)
    {
        var member = new Member
        {
            FullName = "Ayo Adeyemi",
            Email = "ayo@example.com",
            DateOfBirth = new DateOnly(1995, 5, 20),
            MonthlySalary = 250_000m,
            EmploymentStartDate = new DateOnly(2020, 1, 6)
        };
        db.Context.Members.Add(member);
        await db.Context.SaveChangesAsync();
        return member;
    }

    [Fact]
    public async Task Add_creates_an_unverified_document()
    {
        using var db = new TestDb();
        var member = await SeedMember(db);
        var service = new DocumentService(db.Context);

        var doc = await service.AddAsync(member.Id, DocumentType.Id);

        Assert.False(doc.IsVerified);
        Assert.Equal(DocumentType.Id, doc.DocType);
    }

    [Fact]
    public async Task Add_for_unknown_member_throws_not_found()
    {
        using var db = new TestDb();
        var service = new DocumentService(db.Context);

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.AddAsync(Guid.NewGuid(), DocumentType.Id));
    }

    [Fact]
    public async Task Verify_marks_document_as_verified()
    {
        using var db = new TestDb();
        var member = await SeedMember(db);
        var service = new DocumentService(db.Context);
        var doc = await service.AddAsync(member.Id, DocumentType.EmploymentRecord);

        var verified = await service.VerifyAsync(doc.Id);

        Assert.True(verified.IsVerified);
    }
}