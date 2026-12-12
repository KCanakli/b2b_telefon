using B2B.Application.Catalog;
using B2B.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2B.API.Controllers;

[ApiController]
[Route("api/admin/brands")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminBrandsController(IAdminCatalogService catalogService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PhoneBrandDto>>> GetBrands(CancellationToken ct)
    {
        return Ok(await catalogService.GetBrandsAsync(ct));
    }

    [HttpPost]
    public async Task<ActionResult<PhoneBrandDto>> CreateBrand(
        [FromBody] SavePhoneBrandRequest request,
        CancellationToken ct)
    {
        PhoneBrandDto created = await catalogService.CreateBrandAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PhoneBrandDto>> UpdateBrand(
        int id,
        [FromBody] SavePhoneBrandRequest request,
        CancellationToken ct)
    {
        return Ok(await catalogService.UpdateBrandAsync(id, request, ct));
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<PhoneBrandDto>> SetBrandStatus(
        int id,
        [FromBody] UpdateActiveStatusRequest request,
        CancellationToken ct)
    {
        return Ok(await catalogService.SetBrandStatusAsync(id, request.IsActive, ct));
    }
}
