using ContributionSystem.Api.Data;
using ContributionSystem.Api.Domain;
using ContributionSystem.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ContributionSystem.Api.Services;

public interface IDocumentService
{
    Task<Document> AddAsync(Guid memberId, DocumentType docType);
    Task<Document> VerifyAsync(Guid documentId);
}

public class DocumentService(AppDbContext db) : IDocumentService
{
    public async Task<Document> AddAsync(Guid memberId, DocumentType docType)
    {
        if (!await db.Members.AnyAsync(m => m.Id == memberId))
            throw new NotFoundException($"Member {memberId} was not found.");

        var document = new Document { MemberId = memberId, DocType = docType };
        db.Documents.Add(document);
        await db.SaveChangesAsync();
        return document;
    }

    public async Task<Document> VerifyAsync(Guid documentId)
    {
        var document = await db.Documents.FirstOrDefaultAsync(d => d.Id == documentId)
            ?? throw new NotFoundException($"Document {documentId} was not found.");

        document.IsVerified = true;
        await db.SaveChangesAsync();
        return document;
    }
}