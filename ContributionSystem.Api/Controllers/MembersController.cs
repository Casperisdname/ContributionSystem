using ContributionSystem.Api.Dtos;
using ContributionSystem.Api.Services;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace ContributionSystem.Api.Controllers;

[ApiController]
[Route("api/members")]
public class MembersController(
    IMemberService memberService,
    IValidator<RegisterMemberRequest> validator) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Register(RegisterMemberRequest request)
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

        var member = await memberService.RegisterAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = member.Id }, MemberResponse.From(member));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var member = await memberService.GetByIdAsync(id);
        return Ok(MemberResponse.From(member));
    }

    [HttpPatch("{id:guid}/exit")]
    public async Task<IActionResult> Exit(Guid id, ExitMemberRequest request)
    {
        var member = await memberService.ExitAsync(id, request.EndDate);
        return Ok(MemberResponse.From(member));
    }
}