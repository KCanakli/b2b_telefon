namespace B2B.Domain.Enums;

/// <summary>
/// Sipariş yaşam döngüsü durumları (7 zorunlu aşama).
/// </summary>
public enum OrderStatus
{
    New = 1,             // Yeni Sipariş
    PendingApproval = 2, // Onay Bekliyor
    Approved = 3,        // Onaylandı
    Preparing = 4,       // Hazırlanıyor
    Shipped = 5,         // Kargoya Verildi
    Completed = 6,       // Tamamlandı
    Cancelled = 7        // İptal Edildi
}
