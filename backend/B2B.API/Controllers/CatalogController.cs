using B2B.Application.Catalog;
using B2B.Application.Common;
using B2B.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2B.API.Controllers;

[ApiController]
[Route("api/catalog")]
[Authorize]
public sealed class CatalogController(
    ICatalogBrowseService catalogBrowse,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("filters")]
    public async Task<ActionResult<CatalogFilterOptionsDto>> GetFilters(CancellationToken ct)
    {
        return Ok(await catalogBrowse.GetFilterOptionsAsync(ct));
    }

    [HttpGet("products")]
    public async Task<ActionResult<PagedResult<CatalogProductDto>>> SearchProducts(
        [FromQuery] CatalogProductQuery query,
        CancellationToken ct)
    {
        PagedResult<CatalogProductDto> result = await catalogBrowse.SearchProductsAsync(
            query,
            includeInactiveAllowed: currentUser.IsAdmin,
            ct);

        return Ok(result);
    }

    [HttpGet("products/{id:guid}")]
    public async Task<ActionResult<CatalogProductDto>> GetProductDetail(Guid id, CancellationToken ct)
    {
        CatalogProductDto detail = await catalogBrowse.GetProductDetailAsync(
            id,
            includeInactiveAllowed: currentUser.IsAdmin,
            ct);

        return Ok(detail);
    }
}
