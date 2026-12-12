using B2B.Application.Catalog;
using B2B.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2B.API.Controllers;

[ApiController]
[Route("api/admin/categories")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminCategoriesController(IAdminCatalogService catalogService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductCategoryDto>>> GetCategories(CancellationToken ct)
    {
        return Ok(await catalogService.GetCategoriesAsync(ct));
    }

    [HttpPost]
    public async Task<ActionResult<ProductCategoryDto>> CreateCategory(
        [FromBody] SaveProductCategoryRequest request,
        CancellationToken ct)
    {
        ProductCategoryDto created = await catalogService.CreateCategoryAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductCategoryDto>> UpdateCategory(
        int id,
        [FromBody] SaveProductCategoryRequest request,
        CancellationToken ct)
    {
        return Ok(await catalogService.UpdateCategoryAsync(id, request, ct));
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<ProductCategoryDto>> SetCategoryStatus(
        int id,
        [FromBody] UpdateActiveStatusRequest request,
        CancellationToken ct)
    {
        return Ok(await catalogService.SetCategoryStatusAsync(id, request.IsActive, ct));
    }
}
