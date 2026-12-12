using System.ComponentModel.DataAnnotations;

namespace B2B.Application.Shipments;

public sealed record CargoCompanyDto(
    int Id,
    string Name,
    string ProviderCode,
    string TrackingUrlTemplate,
    bool IsActive,
    int ShipmentCount);

public sealed class SaveCargoCompanyRequest
{
    [Required(ErrorMessage = "Kargo firması adı zorunludur.")]
    [MaxLength(80, ErrorMessage = "Firma adı en fazla 80 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Sağlayıcı kodu zorunludur.")]
    [MaxLength(40, ErrorMessage = "Sağlayıcı kodu en fazla 40 karakter olabilir.")]
    public string ProviderCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Takip URL şablonu zorunludur.")]
    [MaxLength(320, ErrorMessage = "URL şablonu en fazla 320 karakter olabilir.")]
    public string TrackingUrlTemplate { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

public sealed record AdminShipmentListItemDto(
    Guid ShipmentId,
    Guid OrderId,
    string OrderNumber,
    string DealerCompanyName,
    int OrderStatusCode,
    string OrderStatusLabel,
    decimal OrderTotalAmount,
    int CargoCompanyId,
    string CargoCompanyName,
    string TrackingNumber,
    string TrackingUrl,
    DateTime ShippedAt,
    string? Description,
    DateTime UpdatedAt);

public sealed class AdminShipmentQuery
{
    public int? CargoCompanyId { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class UpsertShipmentRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir kargo firması seçilmelidir.")]
    public int CargoCompanyId { get; set; }

    [Required(ErrorMessage = "Kargo takip numarası zorunludur.")]
    [MinLength(3, ErrorMessage = "Takip numarası en az 3 karakter olmalıdır.")]
    [MaxLength(80, ErrorMessage = "Takip numarası en fazla 80 karakter olabilir.")]
    public string TrackingNumber { get; set; } = string.Empty;

    public DateTime? ShippedAt { get; set; }

    [MaxLength(400, ErrorMessage = "Kargo açıklaması en fazla 400 karakter olabilir.")]
    public string? Description { get; set; }

    public bool MarkOrderAsShipped { get; set; } = true;
}
