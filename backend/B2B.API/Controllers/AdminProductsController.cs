using B2B.Application.Catalog;
using B2B.Application.Common;
using B2B.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2B.API.Controllers;

[ApiController]
[Route("api/admin/products")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminProductsController(IAdminCatalogService catalogService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<AdminProductDto>>> GetProducts(
        [FromQuery] AdminProductQuery query,
        CancellationToken ct)
    {
        return Ok(await catalogService.GetProductsAsync(query, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AdminProductDto>> GetProductById(Guid id, CancellationToken ct)
    {
        return Ok(await catalogService.GetProductByIdAsync(id, ct));
    }

    [HttpPost]
    public async Task<ActionResult<AdminProductDto>> CreateProduct(
        [FromBody] SaveProductRequest request,
        CancellationToken ct)
    {
        AdminProductDto created = await catalogService.CreateProductAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AdminProductDto>> UpdateProduct(
        Guid id,
        [FromBody] SaveProductRequest request,
        CancellationToken ct)
    {
        return Ok(await catalogService.UpdateProductAsync(id, request, ct));
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<AdminProductDto>> SetProductStatus(
        Guid id,
        [FromBody] UpdateActiveStatusRequest request,
        CancellationToken ct)
    {
        return Ok(await catalogService.SetProductStatusAsync(id, request.IsActive, ct));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteProduct(Guid id, CancellationToken ct)
    {
        await catalogService.DeleteProductAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/image")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<AdminProductDto>> UploadImage(
        Guid id,
        IFormFile? file,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            throw new InvalidOperationException("Yüklenecek görsel dosyası seçilmedi.");
        }

        await using Stream stream = file.OpenReadStream();
        AdminProductDto updated = await catalogService.UploadProductImageAsync(
            id,
            stream,
            file.FileName,
            file.ContentType,
            file.Length,
            ct);

        return Ok(updated);
    }

    [HttpDelete("{id:guid}/image")]
    public async Task<ActionResult<AdminProductDto>> DeleteImage(Guid id, CancellationToken ct)
    {
        return Ok(await catalogService.DeleteProductImageAsync(id, ct));
    }
}
