using B2B.Application.Common;
using B2B.Application.Interfaces;
using B2B.Application.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2B.API.Controllers;

[ApiController]
[Route("api/dealer/orders")]
[Authorize(Policy = "DealerOnly")]
public sealed class DealerOrdersController(
    IOrderService orderService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetOrders(
        [FromQuery] DealerOrderQuery query,
        CancellationToken ct)
    {
        if (!currentUser.DealerId.HasValue) return Unauthorized();
        return Ok(await orderService.GetDealerOrdersAsync(currentUser.DealerId.Value, query, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDetailDto>> GetOrderDetail(Guid id, CancellationToken ct)
    {
        if (!currentUser.DealerId.HasValue) return Unauthorized();
        return Ok(await orderService.GetDealerOrderDetailAsync(currentUser.DealerId.Value, id, ct));
    }

    [HttpPost]
    public async Task<ActionResult<OrderDetailDto>> CreateOrder(
        [FromBody] CreateOrderRequest request,
        CancellationToken ct)
    {
        if (!currentUser.DealerId.HasValue || !currentUser.UserId.HasValue) return Unauthorized();

        OrderDetailDto created = await orderService.CreateOrderFromCartAsync(
            currentUser.DealerId.Value,
            currentUser.UserId.Value,
            request,
            ct);

        return StatusCode(StatusCodes.Status201Created, created);
    }
}
