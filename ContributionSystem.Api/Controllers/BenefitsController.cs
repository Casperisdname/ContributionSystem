using ContributionSystem.Api.Dtos;
using ContributionSystem.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ContributionSystem.Api.Controllers;

[ApiController]
[Route("api/members/{memberId:guid}/benefit-claims")]
public class BenefitsController(IEligibilityService eligibilityService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Claim(Guid memberId)
    {
        var claim = await eligibilityService.ClaimBenefitAsync(memberId);
        return Created($"api/members/{memberId}/benefit-claims/{claim.Id}", BenefitClaimResponse.From(claim));
    }
}