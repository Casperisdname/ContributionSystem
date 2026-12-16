using ContributionSystem.Api.Dtos;
using ContributionSystem.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ContributionSystem.Api.Controllers;

[ApiController]
public class DocumentsController(IDocumentService documentService) : ControllerBase
{
    [HttpPost("api/members/{memberId:guid}/documents")]
    public async Task<IActionResult> Add(Guid memberId, AddDocumentRequest request)
    {
        var doc = await documentService.AddAsync(memberId, request.DocType);
        return Created($"api/documents/{doc.Id}", DocumentResponse.From(doc));
    }

    [HttpPatch("api/documents/{documentId:guid}/verify")]
    public async Task<IActionResult> Verify(Guid documentId)
    {
        var doc = await documentService.VerifyAsync(documentId);
        return Ok(DocumentResponse.From(doc));
    }
}