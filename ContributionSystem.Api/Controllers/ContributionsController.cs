using ContributionSystem.Api.Dtos;
using ContributionSystem.Api.Services;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace ContributionSystem.Api.Controllers;

[ApiController]
[Route("api/members/{memberId:guid}/contributions")]
public class ContributionsController(
    IContributionService contributionService,
    IValidator<AddVoluntaryContributionRequest> validator) : ControllerBase
{
    [HttpPost("voluntary")]
    public async Task<IActionResult> AddVoluntary(Guid memberId, AddVoluntaryContributionRequest request)
    {
        var validation = await validator.ValidateAsync(request);
        if (!validation.IsValid)
        {
            return BadRequest(new
            {
                status = 400,
                errors = validation.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage })
            });
        }

        var contribution = await contributionService.AddVoluntaryAsync(memberId, request.Amount);
        return Created($"api/members/{memberId}/contributions/{contribution.Id}",
            ContributionResponse.From(contribution));
    }
}