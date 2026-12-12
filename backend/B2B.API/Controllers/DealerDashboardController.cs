using B2B.Application.Dealers;
using B2B.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2B.API.Controllers;

[ApiController]
[Route("api/dealer/dashboard")]
[Authorize(Policy = "DealerOnly")]
public sealed class DealerDashboardController(
    IDealerDashboardService dashboardService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DealerDashboardDto>> GetDashboard(CancellationToken ct)
    {
        if (!currentUser.DealerId.HasValue)
        {
            return Unauthorized();
        }

        DealerDashboardDto dto = await dashboardService.GetDashboardAsync(currentUser.DealerId.Value, ct);
        return Ok(dto);
    }
}
