namespace B2B.Application.Interfaces;

public interface ICargoTrackingProvider
{
    string ProviderCode { get; }
    string BuildTrackingUrl(string template, string trackingNumber);
}
