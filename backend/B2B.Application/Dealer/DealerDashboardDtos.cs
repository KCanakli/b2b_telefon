namespace B2B.Application.Dealers;

public sealed record DealerRecentOrderDto(
    Guid Id,
    string OrderNumber,
    int StatusCode,
    string StatusLabel,
    bool IsOpen,
    int ItemCount,
    decimal TotalAmount,
    DateTime CreatedAt,
    string? CargoCompanyName,
    string? TrackingNumber,
    string? TrackingUrl);

public sealed record DealerDashboardDto(
    Guid DealerId,
    string CompanyName,
    string? City,
    int TotalOrders,
    int PendingOrders,
    int PreparingOrders,
    int ShippedOrders,
    int CompletedOrders,
    int CancelledOrders,
    int OpenOrdersCount,
    decimal TotalOrderAmount,
    int CartItemCount,
    IReadOnlyList<DealerRecentOrderDto> RecentOrders);
