using B2B.Application.Common;
using B2B.Application.Orders;

namespace B2B.Application.Interfaces;

public interface IOrderService
{
    Task<OrderDetailDto> CreateOrderFromCartAsync(
        Guid dealerId,
        Guid userId,
        CreateOrderRequest request,
        CancellationToken ct = default);

    Task<PagedResult<OrderListItemDto>> GetDealerOrdersAsync(
        Guid dealerId,
        DealerOrderQuery query,
        CancellationToken ct = default);

    Task<OrderDetailDto> GetDealerOrderDetailAsync(
        Guid dealerId,
        Guid orderId,
        CancellationToken ct = default);

    Task<PagedResult<OrderListItemDto>> GetAdminOrdersAsync(
        AdminOrderQuery query,
        CancellationToken ct = default);

    Task<OrderDetailDto> GetAdminOrderDetailAsync(
        Guid orderId,
        CancellationToken ct = default);

    Task<OrderDetailDto> UpdateOrderStatusAsync(
        Guid orderId,
        Guid adminUserId,
        UpdateOrderStatusRequest request,
        CancellationToken ct = default);
}
