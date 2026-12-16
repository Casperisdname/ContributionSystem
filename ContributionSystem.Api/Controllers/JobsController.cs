using ContributionSystem.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ContributionSystem.Api.Controllers;

[ApiController]
[Route("api/jobs")]
public class JobsController(IMonthlyJobRunner runner) : ControllerBase
{
    // Manual trigger, mainly for testing and demos
    [HttpPost("monthly-contributions")]
    public async Task<IActionResult> RunMonthly()
    {
        var summary = await runner.RunNowAsync();
        return Ok(summary);
    }
}