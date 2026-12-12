namespace B2B.Domain.Entities;

public class Shipment
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public int CargoCompanyId { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;
    public DateTime ShippedAt { get; set; }
    public string? Description { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public CargoCompany CargoCompany { get; set; } = null!;
}
