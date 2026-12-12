using B2B.Application.Admin;
using B2B.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2B.API.Controllers;

[ApiController]
[Route("api/admin/dealers")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminDealersController(IAdminDealerService dealerService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminDealerDto>>> GetDealers(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        CancellationToken ct)
    {
        IReadOnlyList<AdminDealerDto> dealers = await dealerService.GetDealersAsync(search, isActive, ct);
        return Ok(dealers);
    }

    [HttpPost]
    public async Task<ActionResult<AdminDealerDto>> CreateDealer(
        [FromBody] CreateDealerRequest request,
        CancellationToken ct)
    {
        AdminDealerDto created = await dealerService.CreateDealerAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AdminDealerDto>> UpdateDealer(
        Guid id,
        [FromBody] UpdateDealerRequest request,
        CancellationToken ct)
    {
        AdminDealerDto updated = await dealerService.UpdateDealerAsync(id, request, ct);
        return Ok(updated);
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<AdminDealerDto>> SetDealerStatus(
        Guid id,
        [FromBody] UpdateDealerStatusRequest request,
        CancellationToken ct)
    {
        AdminDealerDto updated = await dealerService.SetDealerStatusAsync(id, request.IsActive, ct);
        return Ok(updated);
    }
}
