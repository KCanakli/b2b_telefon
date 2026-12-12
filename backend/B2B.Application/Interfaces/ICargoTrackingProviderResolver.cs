namespace B2B.Application.Interfaces;

public interface ICargoTrackingProviderResolver
{
    ICargoTrackingProvider Resolve(string? providerCode);
}
