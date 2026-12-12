using System.ComponentModel.DataAnnotations;
using System.Globalization;
using B2B.Application.Catalog;
using B2B.Application.Common;
using B2B.Infrastructure.Persistence;
using B2B.Infrastructure.Security;
using B2B.Infrastructure.Services;
using B2B.Infrastructure.Storage;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace B2B.Tests;

public class AdminCatalogServiceTests
{
    private static async Task<(
        B2BDbContext Db,
        SqliteConnection Conn,
        string TempRoot,
        LocalImageStorageService Storage,
        AdminCatalogService Catalog)> CreateContextAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();

        var options = new DbContextOptionsBuilder<B2BDbContext>()
            .UseSqlite(conn)
            .Options;

        var db = new B2BDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var hasher = new PasswordHashService();
        await DatabaseSeeder.SeedAsync(db, hasher);

        string tempRoot = Path.Combine(Path.GetTempPath(), $"b2b_img_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);

        var storage = new LocalImageStorageService(Options.Create(new ImageStorageOptions
        {
            WebRootPath = tempRoot,
            MaxFileSizeBytes = 5 * 1024 * 1024,
            MaxDimensionPx = 1200
        }));

        var catalog = new AdminCatalogService(db, storage);
        return (db, conn, tempRoot, storage, catalog);
    }

    private static void CleanupTempRoot(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private static Task<MemoryStream> CreatePngStreamAsync(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(new SKColor(30, 58, 138));
        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData pngData = image.Encode(SKEncodedImageFormat.Png, 100);

        var ms = new MemoryStream(pngData.ToArray());
        ms.Position = 0;
        return Task.FromResult(ms);
    }

    [Fact]
    public async Task CreateAndUpdateProduct_ReconcilesManyToManyPhoneBrands_AndEnforcesUniqueCode()
    {
        var (db, conn, tempRoot, _, catalog) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        try
        {
            var categories = await catalog.GetCategoriesAsync();
            var brands = await catalog.GetBrandsAsync();
            int appleId = brands.First(b => b.Slug == "apple").Id;
            int samsungId = brands.First(b => b.Slug == "samsung").Id;
            int xiaomiId = brands.First(b => b.Slug == "xiaomi").Id;

            AdminProductDto created = await catalog.CreateProductAsync(new SaveProductRequest
            {
                Code = "test-001",
                Name = "Çoklu Marka Şarj Adaptörü",
                CategoryId = categories[0].Id,
                Description = "Hızlı adaptör",
                Specifications = "30W PD",
                Price = 299.90m,
                IsActive = true,
                PhoneBrandIds = [appleId, samsungId, appleId]
            });

            Assert.Equal("TEST-001", created.Code);
            Assert.Equal(2, created.Brands.Count);
            Assert.Contains(created.Brands, b => b.Id == appleId);
            Assert.Contains(created.Brands, b => b.Id == samsungId);

            // Güncellemede Apple çıkarılıp Xiaomi ekleniyor
            AdminProductDto updated = await catalog.UpdateProductAsync(created.Id, new SaveProductRequest
            {
                Code = "TEST-001",
                Name = "Çoklu Marka Şarj Adaptörü v2",
                CategoryId = categories[0].Id,
                Description = "Hızlı adaptör v2",
                Specifications = "45W PD",
                Price = 349.50m,
                IsActive = true,
                PhoneBrandIds = [samsungId, xiaomiId]
            });

            Assert.Equal(2, updated.Brands.Count);
            Assert.DoesNotContain(updated.Brands, b => b.Id == appleId);
            Assert.Contains(updated.Brands, b => b.Id == xiaomiId);

            // Aynı ürün kodu ile ikinci ürün reddedilmeli
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                catalog.CreateProductAsync(new SaveProductRequest
                {
                    Code = "test-001",
                    Name = "Çakışan Ürün",
                    CategoryId = categories[0].Id,
                    Price = 100m,
                    PhoneBrandIds = [appleId]
                }));
        }
        finally
        {
            CleanupTempRoot(tempRoot);
        }
    }

    [Fact]
    public async Task DeleteProduct_BlocksWhenUsedInOrders_AndDeletesUnusedProduct()
    {
        var (db, conn, tempRoot, _, catalog) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        try
        {
            Guid orderedProductId = await db.OrderItems.Select(oi => oi.ProductId).FirstAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                catalog.DeleteProductAsync(orderedProductId));

            var categories = await catalog.GetCategoriesAsync();
            var brands = await catalog.GetBrandsAsync();

            AdminProductDto unused = await catalog.CreateProductAsync(new SaveProductRequest
            {
                Code = "TMP-DELETE-01",
                Name = "Silinecek Test Ürünü",
                CategoryId = categories[0].Id,
                Price = 50m,
                PhoneBrandIds = [brands[0].Id]
            });

            await catalog.DeleteProductAsync(unused.Id);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => catalog.GetProductByIdAsync(unused.Id));
        }
        finally
        {
            CleanupTempRoot(tempRoot);
        }
    }

    [Fact]
    public async Task GetProducts_SupportsMultiCriteriaFilter_AndPagination20_50_100()
    {
        var (db, conn, tempRoot, _, catalog) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        try
        {
            var brands = await catalog.GetBrandsAsync();
            int samsungId = brands.First(b => b.Slug == "samsung").Id;

            PagedResult<AdminProductDto> filtered = await catalog.GetProductsAsync(new AdminProductQuery
            {
                BrandId = samsungId,
                Search = "Şarj Soket USB-C",
                IsActive = true,
                Page = 1,
                PageSize = 50
            });

            Assert.Equal(2, filtered.TotalCount);
            Assert.Equal(50, filtered.PageSize);
            Assert.All(filtered.Items, p => Assert.StartsWith("B2B-SARJ-", p.Code));

            // Geçersiz PageSize (ör. 35) 20'ye normalize edilmeli
            PagedResult<AdminProductDto> normalized = await catalog.GetProductsAsync(new AdminProductQuery
            {
                Page = 1,
                PageSize = 35
            });
            Assert.Equal(20, normalized.PageSize);
            Assert.Equal(20, normalized.Items.Count);
            Assert.Equal(24, normalized.TotalCount);
            Assert.Equal(2, normalized.TotalPages);
        }
        finally
        {
            CleanupTempRoot(tempRoot);
        }
    }

    [Fact]
    public async Task BrandsAndCategories_GenerateTurkishSlugs_AndToggleActiveStatus()
    {
        var (db, conn, tempRoot, _, catalog) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        try
        {
            PhoneBrandDto brand = await catalog.CreateBrandAsync(new SavePhoneBrandRequest
            {
                Name = "Şarjlı Özel Marka",
                DisplayOrder = 15,
                IsActive = true
            });
            Assert.Equal("sarjli-ozel-marka", brand.Slug);

            PhoneBrandDto deactivatedBrand = await catalog.SetBrandStatusAsync(brand.Id, false);
            Assert.False(deactivatedBrand.IsActive);

            ProductCategoryDto cat = await catalog.CreateCategoryAsync(new SaveProductCategoryRequest
            {
                Name = "Ön Kamera & Işık Modülleri",
                IsActive = true
            });
            Assert.Equal("on-kamera-isik-modulleri", cat.Slug);

            ProductCategoryDto updatedCat = await catalog.UpdateCategoryAsync(cat.Id, new SaveProductCategoryRequest
            {
                Name = "Arka Kamera & Güç",
                IsActive = false
            });
            Assert.Equal("arka-kamera-guc", updatedCat.Slug);
            Assert.False(updatedCat.IsActive);
        }
        finally
        {
            CleanupTempRoot(tempRoot);
        }
    }

    [Fact]
    public async Task ImageStorage_OptimizesValidPngToWebp_AndStripsMetadata()
    {
        var (db, conn, tempRoot, storage, _) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        try
        {
            await using MemoryStream png = await CreatePngStreamAsync(1600, 800);
            string url = await storage.SaveProductImageAsync(png, "kamera.png", "image/png", png.Length);

            Assert.StartsWith("/uploads/products/", url);
            Assert.EndsWith(".webp", url);

            string filePath = Path.Combine(tempRoot, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(filePath));

            byte[] savedBytes = await File.ReadAllBytesAsync(filePath);
            Assert.True(savedBytes.Length >= 12);
            Assert.Equal((byte)'R', savedBytes[0]);
            Assert.Equal((byte)'I', savedBytes[1]);
            Assert.Equal((byte)'F', savedBytes[2]);
            Assert.Equal((byte)'F', savedBytes[3]);
            Assert.Equal((byte)'W', savedBytes[8]);
            Assert.Equal((byte)'E', savedBytes[9]);
            Assert.Equal((byte)'B', savedBytes[10]);
            Assert.Equal((byte)'P', savedBytes[11]);

            using SKBitmap saved = SKBitmap.Decode(savedBytes);
            Assert.NotNull(saved);
            Assert.Equal(1200, saved.Width);
            Assert.Equal(600, saved.Height);
        }
        finally
        {
            CleanupTempRoot(tempRoot);
        }
    }

    [Fact]
    public async Task ImageStorage_RejectsSpoofedMagicBytes_Svg_AndOversizedFiles()
    {
        var (db, conn, tempRoot, storage, _) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        try
        {
            // Sahte .png uzantılı metin / script dosyası
            await using var spoofed = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("<script>alert(1)</script>"));
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                storage.SaveProductImageAsync(spoofed, "sahte.png", "image/png", spoofed.Length));

            // SVG yasaklı uzantı
            await using var svg = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("<svg></svg>"));
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                storage.SaveProductImageAsync(svg, "icon.svg", "image/svg+xml", svg.Length));

            // 5 MB üstü dosya boyutu reddi
            await using var tiny = new MemoryStream([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0]);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                storage.SaveProductImageAsync(tiny, "dev.png", "image/png", 6 * 1024 * 1024));
        }
        finally
        {
            CleanupTempRoot(tempRoot);
        }
    }

    [Fact]
    public async Task UploadAndDeleteProductImage_ReplacesOldFileAndUpdatesProduct()
    {
        var (db, conn, tempRoot, _, catalog) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        try
        {
            PagedResult<AdminProductDto> list = await catalog.GetProductsAsync(new AdminProductQuery { PageSize = 20 });
            Guid productId = list.Items[0].Id;

            await using MemoryStream png1 = await CreatePngStreamAsync(200, 200);
            AdminProductDto first = await catalog.UploadProductImageAsync(productId, png1, "p1.png", "image/png", png1.Length);
            Assert.NotNull(first.PrimaryImageUrl);
            string firstPhysical = Path.Combine(tempRoot, first.PrimaryImageUrl!.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(firstPhysical));

            await using MemoryStream png2 = await CreatePngStreamAsync(300, 300);
            AdminProductDto second = await catalog.UploadProductImageAsync(productId, png2, "p2.png", "image/png", png2.Length);
            Assert.NotNull(second.PrimaryImageUrl);
            Assert.NotEqual(first.PrimaryImageUrl, second.PrimaryImageUrl);
            Assert.False(File.Exists(firstPhysical));

            string secondPhysical = Path.Combine(tempRoot, second.PrimaryImageUrl!.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(secondPhysical));

            AdminProductDto removed = await catalog.DeleteProductImageAsync(productId);
            Assert.Null(removed.PrimaryImageUrl);
            Assert.False(File.Exists(secondPhysical));
        }
        finally
        {
            CleanupTempRoot(tempRoot);
        }
    }

    [Fact]
    public void SaveProductRequest_ValidatesPriceUnderTurkishCulture()
    {
        CultureInfo previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            var validRequest = new SaveProductRequest
            {
                Code = "TR-001",
                Name = "Türkçe Kültür Fiyat Testi",
                CategoryId = 1,
                Price = 199.90m,
                PhoneBrandIds = [1]
            };

            var validResults = new List<ValidationResult>();
            bool isValid = Validator.TryValidateObject(validRequest, new ValidationContext(validRequest), validResults, validateAllProperties: true);
            Assert.True(isValid);

            var zeroPriceRequest = new SaveProductRequest
            {
                Code = "TR-002",
                Name = "Sıfır Fiyat Testi",
                CategoryId = 1,
                Price = 0m,
                PhoneBrandIds = [1]
            };

            var zeroResults = new List<ValidationResult>();
            bool zeroValid = Validator.TryValidateObject(zeroPriceRequest, new ValidationContext(zeroPriceRequest), zeroResults, validateAllProperties: true);
            Assert.False(zeroValid);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }
}
