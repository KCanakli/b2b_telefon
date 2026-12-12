using B2B.Application.Catalog;
using B2B.Application.Interfaces;
using B2B.Application.Shipments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2B.API.Controllers;

[ApiController]
[Route("api/admin/cargo-companies")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminCargoCompaniesController(IShipmentService shipmentService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CargoCompanyDto>>> GetCompanies(
        [FromQuery] bool onlyActive = false,
        CancellationToken ct = default)
    {
        return Ok(await shipmentService.GetCargoCompaniesAsync(onlyActive, ct));
    }

    [HttpPost]
    public async Task<ActionResult<CargoCompanyDto>> CreateCompany(
        [FromBody] SaveCargoCompanyRequest request,
        CancellationToken ct)
    {
        CargoCompanyDto created = await shipmentService.CreateCargoCompanyAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CargoCompanyDto>> UpdateCompany(
        int id,
        [FromBody] SaveCargoCompanyRequest request,
        CancellationToken ct)
    {
        return Ok(await shipmentService.UpdateCargoCompanyAsync(id, request, ct));
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<CargoCompanyDto>> SetCompanyStatus(
        int id,
        [FromBody] UpdateActiveStatusRequest request,
        CancellationToken ct)
    {
        return Ok(await shipmentService.SetCargoCompanyStatusAsync(id, request.IsActive, ct));
    }
}
