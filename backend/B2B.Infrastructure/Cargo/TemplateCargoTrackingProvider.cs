using B2B.Application.Interfaces;

namespace B2B.Infrastructure.Cargo;

/// <summary>
/// Kargo firmasının şablon adresi üzerinden takip URL'si üretir; ileride canlı kargo API'leri
/// aynı ICargoTrackingProvider arayüzüyle sisteme eklenebilir.
/// </summary>
public sealed class TemplateCargoTrackingProvider : ICargoTrackingProvider
{
    public string ProviderCode => "DEFAULT_TEMPLATE";

    public string BuildTrackingUrl(string template, string trackingNumber)
    {
        if (string.IsNullOrWhiteSpace(template) || string.IsNullOrWhiteSpace(trackingNumber))
        {
            return string.Empty;
        }

        return template.Replace("{trackingNumber}", Uri.EscapeDataString(trackingNumber.Trim()), StringComparison.OrdinalIgnoreCase);
    }
}
