namespace B2B.Application.Admin;

public sealed record OrderStatusStatDto(
    int StatusCode,
    string StatusKey,
    string StatusLabel,
    int Count,
    decimal TotalAmount);

public sealed record SalesTrendPointDto(
    string IsoDate,
    string DateLabel,
    int OrderCount,
    decimal TotalAmount);

public sealed record RecentOrderDto(
    Guid Id,
    string OrderNumber,
    string DealerCompanyName,
    int StatusCode,
    string StatusLabel,
    int ItemCount,
    decimal TotalAmount,
    DateTime CreatedAt,
    string? CargoCompanyName,
    string? TrackingNumber);

public sealed record AdminDashboardDto(
    int TotalProducts,
    int ActiveProducts,
    int TotalDealers,
    int ActiveDealers,
    int NewOrders,
    int PendingApprovalOrders,
    int ApprovedOrders,
    int PreparingOrders,
    int ShippedOrders,
    int CompletedOrders,
    int CancelledOrders,
    decimal TotalOrderAmount,
    decimal CompletedOrderAmount,
    IReadOnlyList<OrderStatusStatDto> StatusDistribution,
    IReadOnlyList<SalesTrendPointDto> DailySalesTrend,
    IReadOnlyList<RecentOrderDto> RecentOrders);
