using B2B.Application.Interfaces;

namespace B2B.Infrastructure.Cargo;

/// <summary>
/// Kargo firması koduna göre uygun takip sağlayıcısını çözümler; canlı kargo API adaptörleri eklendiğinde otomatik seçilir.
/// </summary>
public sealed class CargoTrackingProviderResolver(IEnumerable<ICargoTrackingProvider> providers)
    : ICargoTrackingProviderResolver
{
    private readonly IReadOnlyList<ICargoTrackingProvider> _providers = providers.ToList();

    public ICargoTrackingProvider Resolve(string? providerCode)
    {
        if (!string.IsNullOrWhiteSpace(providerCode))
        {
            ICargoTrackingProvider? matched = _providers.FirstOrDefault(p =>
                string.Equals(p.ProviderCode, providerCode.Trim(), StringComparison.OrdinalIgnoreCase));
            if (matched is not null)
            {
                return matched;
            }
        }

        return _providers.First(p => string.Equals(p.ProviderCode, "DEFAULT_TEMPLATE", StringComparison.OrdinalIgnoreCase));
    }
}
