using B2B.Application.Common;
using B2B.Application.Orders;
using B2B.Application.Shipments;

namespace B2B.Application.Interfaces;

public interface IShipmentService
{
    Task<IReadOnlyList<CargoCompanyDto>> GetCargoCompaniesAsync(
        bool onlyActive = false,
        CancellationToken ct = default);

    Task<CargoCompanyDto> CreateCargoCompanyAsync(
        SaveCargoCompanyRequest request,
        CancellationToken ct = default);

    Task<CargoCompanyDto> UpdateCargoCompanyAsync(
        int id,
        SaveCargoCompanyRequest request,
        CancellationToken ct = default);

    Task<CargoCompanyDto> SetCargoCompanyStatusAsync(
        int id,
        bool isActive,
        CancellationToken ct = default);

    Task<PagedResult<AdminShipmentListItemDto>> GetAdminShipmentsAsync(
        AdminShipmentQuery query,
        CancellationToken ct = default);

    Task<OrderDetailDto> UpsertOrderShipmentAsync(
        Guid orderId,
        Guid adminUserId,
        UpsertShipmentRequest request,
        CancellationToken ct = default);

    Task<OrderDetailDto> DeleteOrderShipmentAsync(
        Guid orderId,
        CancellationToken ct = default);
}
