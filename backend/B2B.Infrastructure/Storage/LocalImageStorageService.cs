using B2B.Application.Interfaces;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace B2B.Infrastructure.Storage;

public sealed class LocalImageStorageService(IOptions<ImageStorageOptions> options) : IImageStorageService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp"
    };

    private readonly ImageStorageOptions _options = options.Value;

    public async Task<string> SaveProductImageAsync(
        Stream content,
        string fileName,
        string contentType,
        long length,
        CancellationToken ct = default)
    {
        if (length <= 0 || length > _options.MaxFileSizeBytes)
        {
            throw new InvalidOperationException("Görsel dosyası boş olamaz ve 5 MB boyutunu aşamaz.");
        }

        string ext = Path.GetExtension(fileName ?? string.Empty);
        if (string.IsNullOrWhiteSpace(ext) ||
            !AllowedExtensions.Contains(ext) ||
            string.IsNullOrWhiteSpace(contentType) ||
            !AllowedContentTypes.Contains(contentType.Trim()))
        {
            throw new InvalidOperationException("Yalnızca JPG, PNG veya WebP görsel dosyaları yüklenebilir.");
        }

        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);

        if (buffer.Length == 0 || buffer.Length > _options.MaxFileSizeBytes)
        {
            throw new InvalidOperationException("Görsel dosyası boş olamaz ve 5 MB boyutunu aşamaz.");
        }

        byte[] rawBytes = buffer.ToArray();
        if (!HasValidMagicBytes(rawBytes))
        {
            throw new InvalidOperationException("Yalnızca geçerli JPG, PNG veya WebP görsel dosyaları yüklenebilir.");
        }

        using SKBitmap? decoded = SKBitmap.Decode(rawBytes);
        if (decoded is null || decoded.Width <= 0 || decoded.Height <= 0)
        {
            throw new InvalidOperationException("Yüklenen dosya geçerli bir görsel olarak çözümlenemedi.");
        }

        SKBitmap target = decoded;
        SKBitmap? resized = null;

        try
        {
            if (decoded.Width > _options.MaxDimensionPx || decoded.Height > _options.MaxDimensionPx)
            {
                double scale = Math.Min(
                    _options.MaxDimensionPx / (double)decoded.Width,
                    _options.MaxDimensionPx / (double)decoded.Height);

                int newWidth = Math.Max(1, (int)Math.Round(decoded.Width * scale));
                int newHeight = Math.Max(1, (int)Math.Round(decoded.Height * scale));

                resized = decoded.Resize(
                    new SKImageInfo(newWidth, newHeight),
                    new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
                    ?? throw new InvalidOperationException("Görsel yeniden boyutlandırılamadı.");

                target = resized;
            }

            // Ham piksel verisinden WebP kodlayarak tüm EXIF/XMP/IPTC üstverilerini temizler
            using SKImage skImage = SKImage.FromBitmap(target);
            using SKData webpData = skImage.Encode(SKEncodedImageFormat.Webp, 82)
                ?? throw new InvalidOperationException("Görsel WebP formatına dönüştürülemedi.");

            string productsDir = Path.Combine(_options.WebRootPath, "uploads", "products");
            Directory.CreateDirectory(productsDir);

            string outputFileName = $"{Guid.NewGuid():N}.webp";
            string physicalPath = Path.Combine(productsDir, outputFileName);

            await File.WriteAllBytesAsync(physicalPath, webpData.ToArray(), ct);

            return $"/uploads/products/{outputFileName}";
        }
        finally
        {
            resized?.Dispose();
        }
    }

    public Task DeleteIfExistsAsync(string? relativeUrl, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(relativeUrl))
        {
            return Task.CompletedTask;
        }

        string trimmed = relativeUrl.Trim().TrimStart('/');
        string normalizedRoot = Path.GetFullPath(Path.Combine(_options.WebRootPath, "uploads"));
        string targetPath = Path.GetFullPath(Path.Combine(_options.WebRootPath, trimmed.Replace('/', Path.DirectorySeparatorChar)));

        if (!targetPath.StartsWith(normalizedRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        if (File.Exists(targetPath))
        {
            File.Delete(targetPath);
        }

        return Task.CompletedTask;
    }

    private static bool HasValidMagicBytes(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 12)
        {
            return false;
        }

        bool isJpeg = bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;

        bool isPng = bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
            && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A;

        bool isWebp = bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
            && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50;

        return isJpeg || isPng || isWebp;
    }
}
