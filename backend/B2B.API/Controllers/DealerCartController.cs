using B2B.Application.Carts;
using B2B.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2B.API.Controllers;

[ApiController]
[Route("api/dealer/cart")]
[Authorize(Policy = "DealerOnly")]
public sealed class DealerCartController(
    IDealerCartService cartService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CartDto>> GetCart(CancellationToken ct)
    {
        if (!currentUser.DealerId.HasValue) return Unauthorized();
        return Ok(await cartService.GetCartAsync(currentUser.DealerId.Value, ct));
    }

    [HttpPost("items")]
    public async Task<ActionResult<CartDto>> AddItem(
        [FromBody] AddCartItemRequest request,
        CancellationToken ct)
    {
        if (!currentUser.DealerId.HasValue) return Unauthorized();
        return Ok(await cartService.AddItemAsync(currentUser.DealerId.Value, request, ct));
    }

    [HttpPut("items/{productId:guid}")]
    public async Task<ActionResult<CartDto>> UpdateItemQuantity(
        Guid productId,
        [FromBody] UpdateCartItemRequest request,
        CancellationToken ct)
    {
        if (!currentUser.DealerId.HasValue) return Unauthorized();
        return Ok(await cartService.UpdateItemQuantityAsync(currentUser.DealerId.Value, productId, request.Quantity, ct));
    }

    [HttpDelete("items/{productId:guid}")]
    public async Task<ActionResult<CartDto>> RemoveItem(Guid productId, CancellationToken ct)
    {
        if (!currentUser.DealerId.HasValue) return Unauthorized();
        return Ok(await cartService.RemoveItemAsync(currentUser.DealerId.Value, productId, ct));
    }

    [HttpDelete]
    public async Task<ActionResult<CartDto>> ClearCart(CancellationToken ct)
    {
        if (!currentUser.DealerId.HasValue) return Unauthorized();
        return Ok(await cartService.ClearCartAsync(currentUser.DealerId.Value, ct));
    }
}
