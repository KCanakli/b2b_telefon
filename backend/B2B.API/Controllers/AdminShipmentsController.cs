using B2B.Application.Common;
using B2B.Application.Interfaces;
using B2B.Application.Orders;
using B2B.Application.Shipments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2B.API.Controllers;

[ApiController]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminShipmentsController(
    IShipmentService shipmentService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("api/admin/shipments")]
    public async Task<ActionResult<PagedResult<AdminShipmentListItemDto>>> GetShipments(
        [FromQuery] AdminShipmentQuery query,
        CancellationToken ct)
    {
        return Ok(await shipmentService.GetAdminShipmentsAsync(query, ct));
    }

    [HttpPut("api/admin/orders/{orderId:guid}/shipment")]
    public async Task<ActionResult<OrderDetailDto>> UpsertOrderShipment(
        Guid orderId,
        [FromBody] UpsertShipmentRequest request,
        CancellationToken ct)
    {
        if (!currentUser.UserId.HasValue) return Unauthorized();

        OrderDetailDto updated = await shipmentService.UpsertOrderShipmentAsync(
            orderId,
            currentUser.UserId.Value,
            request,
            ct);

        return Ok(updated);
    }

    [HttpDelete("api/admin/orders/{orderId:guid}/shipment")]
    public async Task<ActionResult<OrderDetailDto>> DeleteOrderShipment(
        Guid orderId,
        CancellationToken ct)
    {
        return Ok(await shipmentService.DeleteOrderShipmentAsync(orderId, ct));
    }
}
