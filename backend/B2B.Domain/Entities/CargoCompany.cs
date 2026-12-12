namespace B2B.Domain.Entities;

public class CargoCompany
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ProviderCode { get; set; } = string.Empty;
    public string TrackingUrlTemplate { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<Shipment> Shipments { get; set; } = new List<Shipment>();
}
