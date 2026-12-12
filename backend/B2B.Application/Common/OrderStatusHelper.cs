using B2B.Domain.Enums;

namespace B2B.Application.Common;

public static class OrderStatusHelper
{
    public static readonly IReadOnlyList<OrderStatus> AllStatuses =
    [
        OrderStatus.New,
        OrderStatus.PendingApproval,
        OrderStatus.Approved,
        OrderStatus.Preparing,
        OrderStatus.Shipped,
        OrderStatus.Completed,
        OrderStatus.Cancelled
    ];

    public static string GetKey(OrderStatus status) => status switch
    {
        OrderStatus.New => "new",
        OrderStatus.PendingApproval => "pending_approval",
        OrderStatus.Approved => "approved",
        OrderStatus.Preparing => "preparing",
        OrderStatus.Shipped => "shipped",
        OrderStatus.Completed => "completed",
        OrderStatus.Cancelled => "cancelled",
        _ => "unknown"
    };

    public static string GetLabel(OrderStatus status) => status switch
    {
        OrderStatus.New => "Yeni Sipariş",
        OrderStatus.PendingApproval => "Onay Bekliyor",
        OrderStatus.Approved => "Onaylandı",
        OrderStatus.Preparing => "Hazırlanıyor",
        OrderStatus.Shipped => "Kargoya Verildi",
        OrderStatus.Completed => "Tamamlandı",
        OrderStatus.Cancelled => "İptal Edildi",
        _ => "Bilinmiyor"
    };
}
