using System.ComponentModel.DataAnnotations;

namespace B2B.Application.Orders;

public sealed record OrderItemDto(
    Guid Id,
    Guid ProductId,
    string ProductCode,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record OrderStatusHistoryDto(
    Guid Id,
    int? OldStatusCode,
    string? OldStatusLabel,
    int NewStatusCode,
    string NewStatusLabel,
    string ChangedByName,
    string? Note,
    DateTime ChangedAt);

public sealed record OrderShipmentDto(
    int CargoCompanyId,
    string CargoCompanyName,
    string TrackingNumber,
    string TrackingUrl,
    DateTime ShippedAt,
    string? Description);

public sealed record OrderListItemDto(
    Guid Id,
    string OrderNumber,
    Guid DealerId,
    string DealerCompanyName,
    int StatusCode,
    string StatusLabel,
    bool IsOpen,
    int ItemCount,
    decimal TotalAmount,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string? CargoCompanyName,
    string? TrackingNumber,
    string? TrackingUrl);

public sealed record OrderDetailDto(
    Guid Id,
    string OrderNumber,
    Guid DealerId,
    string DealerCompanyName,
    string DealerFullName,
    string DealerEmail,
    string? DealerPhone,
    string? DealerCity,
    int StatusCode,
    string StatusLabel,
    bool IsOpen,
    decimal TotalAmount,
    string? DealerNote,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<OrderItemDto> Items,
    IReadOnlyList<OrderStatusHistoryDto> StatusHistory,
    OrderShipmentDto? Shipment);

public sealed class CreateOrderRequest
{
    [MaxLength(500, ErrorMessage = "Sipariş notu en fazla 500 karakter olabilir.")]
    public string? DealerNote { get; set; }
}

public sealed class UpdateOrderStatusRequest
{
    [Range(1, 7, ErrorMessage = "Geçerli bir sipariş durumu seçilmelidir.")]
    public int NewStatus { get; set; }

    [MaxLength(400, ErrorMessage = "Açıklama en fazla 400 karakter olabilir.")]
    public string? Note { get; set; }
}

public sealed class DealerOrderQuery
{
    public string? Group { get; set; }
    public bool? OnlyOpen { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class AdminOrderQuery
{
    public int? Status { get; set; }
    public Guid? DealerId { get; set; }
    public bool? OnlyOpen { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
