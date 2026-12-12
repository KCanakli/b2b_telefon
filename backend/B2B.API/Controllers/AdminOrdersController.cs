using B2B.Application.Common;
using B2B.Application.Interfaces;
using B2B.Application.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2B.API.Controllers;

[ApiController]
[Route("api/admin/orders")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminOrdersController(
    IOrderService orderService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetOrders(
        [FromQuery] AdminOrderQuery query,
        CancellationToken ct)
    {
        return Ok(await orderService.GetAdminOrdersAsync(query, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDetailDto>> GetOrderDetail(Guid id, CancellationToken ct)
    {
        return Ok(await orderService.GetAdminOrderDetailAsync(id, ct));
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<OrderDetailDto>> UpdateOrderStatus(
        Guid id,
        [FromBody] UpdateOrderStatusRequest request,
        CancellationToken ct)
    {
        if (!currentUser.UserId.HasValue) return Unauthorized();

        OrderDetailDto updated = await orderService.UpdateOrderStatusAsync(
            id,
            currentUser.UserId.Value,
            request,
            ct);

        return Ok(updated);
    }
}
