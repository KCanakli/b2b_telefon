namespace B2B.Infrastructure.Storage;

public sealed class ImageStorageOptions
{
    public string WebRootPath { get; set; } = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
    public long MaxFileSizeBytes { get; set; } = 5 * 1024 * 1024;
    public int MaxDimensionPx { get; set; } = 1200;
}
