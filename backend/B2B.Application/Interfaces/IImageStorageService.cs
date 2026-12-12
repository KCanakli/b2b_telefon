namespace B2B.Application.Interfaces;

public interface IImageStorageService
{
    Task<string> SaveProductImageAsync(
        Stream content,
        string fileName,
        string contentType,
        long length,
        CancellationToken ct = default);

    Task DeleteIfExistsAsync(string? relativeUrl, CancellationToken ct = default);
}
