using System.Globalization;
using B2B.Application.Catalog;
using B2B.Application.Common;
using B2B.Application.Interfaces;
using B2B.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace B2B.Infrastructure.Services;

public sealed class AdminCatalogService(
    IB2BDbContext db,
    IImageStorageService imageStorage) : IAdminCatalogService
{
    private static readonly CompareInfo TrCompare = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
    public async Task<IReadOnlyList<PhoneBrandDto>> GetBrandsAsync(CancellationToken ct = default)
    {
        return await db.PhoneBrands
            .AsNoTracking()
            .OrderBy(b => b.DisplayOrder)
            .ThenBy(b => b.Name)
            .Select(b => new PhoneBrandDto(
                b.Id,
                b.Name,
                b.Slug,
                b.DisplayOrder,
                b.IsActive,
                b.ProductPhoneBrands.Count))
            .ToListAsync(ct);
    }

    public async Task<PhoneBrandDto> CreateBrandAsync(SavePhoneBrandRequest request, CancellationToken ct = default)
    {
        string name = request.Name.Trim();
        string slug = SlugHelper.ToSlug(name);
        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new InvalidOperationException("Geçerli bir marka adı giriniz.");
        }

        if (await db.PhoneBrands.AnyAsync(b => b.Slug == slug || b.Name.ToLower() == name.ToLower(), ct))
        {
            throw new InvalidOperationException("Bu telefon markası zaten tanımlı.");
        }

        var brand = new PhoneBrand
        {
            Name = name,
            Slug = slug,
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive
        };

        db.PhoneBrands.Add(brand);
        await db.SaveChangesAsync(ct);

        return new PhoneBrandDto(brand.Id, brand.Name, brand.Slug, brand.DisplayOrder, brand.IsActive, 0);
    }

    public async Task<PhoneBrandDto> UpdateBrandAsync(int id, SavePhoneBrandRequest request, CancellationToken ct = default)
    {
        PhoneBrand brand = await db.PhoneBrands
            .Include(b => b.ProductPhoneBrands)
            .FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new KeyNotFoundException("Güncellenecek telefon markası bulunamadı.");

        string name = request.Name.Trim();
        string slug = SlugHelper.ToSlug(name);
        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new InvalidOperationException("Geçerli bir marka adı giriniz.");
        }

        if (await db.PhoneBrands.AnyAsync(b => b.Id != id && (b.Slug == slug || b.Name.ToLower() == name.ToLower()), ct))
        {
            throw new InvalidOperationException("Aynı ad veya kısa ada sahip başka bir telefon markası mevcut.");
        }

        brand.Name = name;
        brand.Slug = slug;
        brand.DisplayOrder = request.DisplayOrder;
        brand.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);

        return new PhoneBrandDto(brand.Id, brand.Name, brand.Slug, brand.DisplayOrder, brand.IsActive, brand.ProductPhoneBrands.Count);
    }

    public async Task<PhoneBrandDto> SetBrandStatusAsync(int id, bool isActive, CancellationToken ct = default)
    {
        PhoneBrand brand = await db.PhoneBrands
            .Include(b => b.ProductPhoneBrands)
            .FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new KeyNotFoundException("Telefon markası bulunamadı.");

        brand.IsActive = isActive;
        await db.SaveChangesAsync(ct);

        return new PhoneBrandDto(brand.Id, brand.Name, brand.Slug, brand.DisplayOrder, brand.IsActive, brand.ProductPhoneBrands.Count);
    }

    public async Task<IReadOnlyList<ProductCategoryDto>> GetCategoriesAsync(CancellationToken ct = default)
    {
        return await db.ProductCategories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new ProductCategoryDto(
                c.Id,
                c.Name,
                c.Slug,
                c.IsActive,
                c.Products.Count))
            .ToListAsync(ct);
    }

    public async Task<ProductCategoryDto> CreateCategoryAsync(SaveProductCategoryRequest request, CancellationToken ct = default)
    {
        string name = request.Name.Trim();
        string slug = SlugHelper.ToSlug(name);
        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new InvalidOperationException("Geçerli bir kategori adı giriniz.");
        }

        if (await db.ProductCategories.AnyAsync(c => c.Slug == slug || c.Name.ToLower() == name.ToLower(), ct))
        {
            throw new InvalidOperationException("Bu ürün kategorisi zaten tanımlı.");
        }

        var category = new ProductCategory
        {
            Name = name,
            Slug = slug,
            IsActive = request.IsActive
        };

        db.ProductCategories.Add(category);
        await db.SaveChangesAsync(ct);

        return new ProductCategoryDto(category.Id, category.Name, category.Slug, category.IsActive, 0);
    }

    public async Task<ProductCategoryDto> UpdateCategoryAsync(int id, SaveProductCategoryRequest request, CancellationToken ct = default)
    {
        ProductCategory category = await db.ProductCategories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new KeyNotFoundException("Güncellenecek kategori bulunamadı.");

        string name = request.Name.Trim();
        string slug = SlugHelper.ToSlug(name);
        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new InvalidOperationException("Geçerli bir kategori adı giriniz.");
        }

        if (await db.ProductCategories.AnyAsync(c => c.Id != id && (c.Slug == slug || c.Name.ToLower() == name.ToLower()), ct))
        {
            throw new InvalidOperationException("Aynı ad veya kısa ada sahip başka bir kategori mevcut.");
        }

        category.Name = name;
        category.Slug = slug;
        category.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);

        return new ProductCategoryDto(category.Id, category.Name, category.Slug, category.IsActive, category.Products.Count);
    }

    public async Task<ProductCategoryDto> SetCategoryStatusAsync(int id, bool isActive, CancellationToken ct = default)
    {
        ProductCategory category = await db.ProductCategories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new KeyNotFoundException("Kategori bulunamadı.");

        category.IsActive = isActive;
        await db.SaveChangesAsync(ct);

        return new ProductCategoryDto(category.Id, category.Name, category.Slug, category.IsActive, category.Products.Count);
    }

    public async Task<PagedResult<AdminProductDto>> GetProductsAsync(AdminProductQuery query, CancellationToken ct = default)
    {
        int pageSize = PagedResult<AdminProductDto>.NormalizePageSize(query.PageSize);
        int page = query.Page < 1 ? 1 : query.Page;

        IQueryable<Product> q = db.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.Category)
            .Include(p => p.Images)
            .Include(p => p.ProductPhoneBrands)
                .ThenInclude(pb => pb.PhoneBrand);

        if (query.CategoryId.HasValue)
        {
            q = q.Where(p => p.CategoryId == query.CategoryId.Value);
        }

        if (query.BrandId.HasValue)
        {
            int brandId = query.BrandId.Value;
            q = q.Where(p => p.ProductPhoneBrands.Any(pb => pb.PhoneBrandId == brandId));
        }

        if (query.IsActive.HasValue)
        {
            bool active = query.IsActive.Value;
            q = q.Where(p => p.IsActive == active);
        }

        if (query.MinPrice.HasValue)
        {
            decimal min = query.MinPrice.Value;
            q = q.Where(p => p.Price >= min);
        }

        if (query.MaxPrice.HasValue)
        {
            decimal max = query.MaxPrice.Value;
            q = q.Where(p => p.Price <= max);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string[] tokens = query.Search.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            List<Product> candidates = await q
                .OrderByDescending(p => p.UpdatedAt)
                .ThenBy(p => p.Code)
                .ToListAsync(ct);

            List<Product> matched = candidates
                .Where(p => tokens.All(token => MatchesTurkishToken(p, token)))
                .ToList();

            int filteredTotal = matched.Count;
            int filteredTotalPages = filteredTotal == 0 ? 1 : (int)Math.Ceiling(filteredTotal / (double)pageSize);
            if (page > filteredTotalPages)
            {
                page = filteredTotalPages;
            }

            List<Product> pagedMatched = matched
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return new PagedResult<AdminProductDto>
            {
                Items = pagedMatched.Select(MapProductDto).ToList(),
                TotalCount = filteredTotal,
                Page = page,
                PageSize = pageSize
            };
        }

        int totalCount = await q.CountAsync(ct);
        int totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (page > totalPages)
        {
            page = totalPages;
        }

        List<Product> rows = await q
            .OrderByDescending(p => p.UpdatedAt)
            .ThenBy(p => p.Code)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<AdminProductDto>
        {
            Items = rows.Select(MapProductDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    private static bool MatchesTurkishToken(Product p, string token) =>
        TrCompare.IndexOf(p.Code, token, CompareOptions.IgnoreCase) >= 0 ||
        TrCompare.IndexOf(p.Name, token, CompareOptions.IgnoreCase) >= 0 ||
        (p.Description is not null && TrCompare.IndexOf(p.Description, token, CompareOptions.IgnoreCase) >= 0) ||
        (p.Specifications is not null && TrCompare.IndexOf(p.Specifications, token, CompareOptions.IgnoreCase) >= 0);

    public async Task<AdminProductDto> GetProductByIdAsync(Guid id, CancellationToken ct = default)
    {
        Product product = await LoadProductWithDetailsAsync(id, asNoTracking: true, ct)
            ?? throw new KeyNotFoundException("Ürün bulunamadı.");

        return MapProductDto(product);
    }

    public async Task<AdminProductDto> CreateProductAsync(SaveProductRequest request, CancellationToken ct = default)
    {
        string normalizedCode = request.Code.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(p => p.Code.ToUpper() == normalizedCode, ct))
        {
            throw new InvalidOperationException($"'{normalizedCode}' ürün kodu zaten başka bir üründe kullanılıyor.");
        }

        if (!await db.ProductCategories.AnyAsync(c => c.Id == request.CategoryId, ct))
        {
            throw new InvalidOperationException("Seçilen ürün kategorisi bulunamadı.");
        }

        List<int> distinctBrandIds = request.PhoneBrandIds.Distinct().ToList();
        int existingBrandCount = await db.PhoneBrands.CountAsync(b => distinctBrandIds.Contains(b.Id), ct);
        if (distinctBrandIds.Count == 0 || existingBrandCount != distinctBrandIds.Count)
        {
            throw new InvalidOperationException("Seçilen telefon markalarından biri veya birkaçı geçersiz.");
        }

        DateTime now = DateTime.UtcNow;
        var product = new Product
        {
            Id = Guid.NewGuid(),
            CategoryId = request.CategoryId,
            Code = normalizedCode,
            Name = request.Name.Trim(),
            Description = NormalizeOptional(request.Description),
            Specifications = NormalizeOptional(request.Specifications),
            Price = decimal.Round(request.Price, 2, MidpointRounding.AwayFromZero),
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (int brandId in distinctBrandIds)
        {
            product.ProductPhoneBrands.Add(new ProductPhoneBrand
            {
                ProductId = product.Id,
                PhoneBrandId = brandId
            });
        }

        db.Products.Add(product);
        await db.SaveChangesAsync(ct);

        Product loaded = (await LoadProductWithDetailsAsync(product.Id, asNoTracking: true, ct))!;
        return MapProductDto(loaded);
    }

    public async Task<AdminProductDto> UpdateProductAsync(Guid id, SaveProductRequest request, CancellationToken ct = default)
    {
        Product product = await db.Products
            .Include(p => p.ProductPhoneBrands)
            .FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new KeyNotFoundException("Güncellenecek ürün bulunamadı.");

        string normalizedCode = request.Code.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(p => p.Id != id && p.Code.ToUpper() == normalizedCode, ct))
        {
            throw new InvalidOperationException($"'{normalizedCode}' ürün kodu başka bir üründe kullanılıyor.");
        }

        if (!await db.ProductCategories.AnyAsync(c => c.Id == request.CategoryId, ct))
        {
            throw new InvalidOperationException("Seçilen ürün kategorisi bulunamadı.");
        }

        List<int> distinctBrandIds = request.PhoneBrandIds.Distinct().ToList();
        int existingBrandCount = await db.PhoneBrands.CountAsync(b => distinctBrandIds.Contains(b.Id), ct);
        if (distinctBrandIds.Count == 0 || existingBrandCount != distinctBrandIds.Count)
        {
            throw new InvalidOperationException("Seçilen telefon markalarından biri veya birkaçı geçersiz.");
        }

        product.CategoryId = request.CategoryId;
        product.Code = normalizedCode;
        product.Name = request.Name.Trim();
        product.Description = NormalizeOptional(request.Description);
        product.Specifications = NormalizeOptional(request.Specifications);
        product.Price = decimal.Round(request.Price, 2, MidpointRounding.AwayFromZero);
        product.IsActive = request.IsActive;
        product.UpdatedAt = DateTime.UtcNow;

        List<ProductPhoneBrand> toRemove = product.ProductPhoneBrands
            .Where(pb => !distinctBrandIds.Contains(pb.PhoneBrandId))
            .ToList();
        foreach (ProductPhoneBrand rem in toRemove)
        {
            db.ProductPhoneBrands.Remove(rem);
        }

        HashSet<int> currentBrandIds = product.ProductPhoneBrands.Select(pb => pb.PhoneBrandId).ToHashSet();
        foreach (int brandId in distinctBrandIds)
        {
            if (!currentBrandIds.Contains(brandId))
            {
                db.ProductPhoneBrands.Add(new ProductPhoneBrand
                {
                    ProductId = product.Id,
                    PhoneBrandId = brandId
                });
            }
        }

        await db.SaveChangesAsync(ct);

        Product loaded = (await LoadProductWithDetailsAsync(product.Id, asNoTracking: true, ct))!;
        return MapProductDto(loaded);
    }

    public async Task<AdminProductDto> SetProductStatusAsync(Guid id, bool isActive, CancellationToken ct = default)
    {
        Product product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new KeyNotFoundException("Ürün bulunamadı.");

        product.IsActive = isActive;
        product.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        Product loaded = (await LoadProductWithDetailsAsync(product.Id, asNoTracking: true, ct))!;
        return MapProductDto(loaded);
    }

    public async Task DeleteProductAsync(Guid id, CancellationToken ct = default)
    {
        Product product = await db.Products
            .AsSplitQuery()
            .Include(p => p.Images)
            .Include(p => p.ProductPhoneBrands)
            .Include(p => p.CartItems)
            .FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new KeyNotFoundException("Silinecek ürün bulunamadı.");

        if (await db.OrderItems.AnyAsync(oi => oi.ProductId == id, ct))
        {
            throw new InvalidOperationException(
                "Bu ürün geçmiş siparişlerde kullanıldığı için silinemez. Bunun yerine pasife alabilirsiniz.");
        }

        List<string> imagePaths = product.Images.Select(i => i.FilePath).ToList();

        foreach (CartItem ci in product.CartItems.ToList())
        {
            db.CartItems.Remove(ci);
        }

        foreach (ProductPhoneBrand pb in product.ProductPhoneBrands.ToList())
        {
            db.ProductPhoneBrands.Remove(pb);
        }

        foreach (ProductImage img in product.Images.ToList())
        {
            db.ProductImages.Remove(img);
        }

        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);

        foreach (string path in imagePaths)
        {
            await imageStorage.DeleteIfExistsAsync(path, ct);
        }
    }

    public async Task<AdminProductDto> UploadProductImageAsync(
        Guid productId,
        Stream content,
        string fileName,
        string contentType,
        long length,
        CancellationToken ct = default)
    {
        Product product = await db.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == productId, ct)
            ?? throw new KeyNotFoundException("Görsel eklenecek ürün bulunamadı.");

        string newUrl = await imageStorage.SaveProductImageAsync(content, fileName, contentType, length, ct);
        List<string> oldPaths = product.Images.Select(i => i.FilePath).ToList();

        foreach (ProductImage existingImg in product.Images.ToList())
        {
            db.ProductImages.Remove(existingImg);
        }

        db.ProductImages.Add(new ProductImage
        {
            Id = Guid.NewGuid(),
            ProductId = product.Id,
            FilePath = newUrl,
            AltText = product.Name,
            IsPrimary = true,
            SortOrder = 1
        });

        product.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        foreach (string oldPath in oldPaths)
        {
            await imageStorage.DeleteIfExistsAsync(oldPath, ct);
        }

        Product loaded = (await LoadProductWithDetailsAsync(product.Id, asNoTracking: true, ct))!;
        return MapProductDto(loaded);
    }

    public async Task<AdminProductDto> DeleteProductImageAsync(Guid productId, CancellationToken ct = default)
    {
        Product product = await db.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == productId, ct)
            ?? throw new KeyNotFoundException("Ürün bulunamadı.");

        List<string> oldPaths = product.Images.Select(i => i.FilePath).ToList();
        foreach (ProductImage existingImg in product.Images.ToList())
        {
            db.ProductImages.Remove(existingImg);
        }

        product.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        foreach (string oldPath in oldPaths)
        {
            await imageStorage.DeleteIfExistsAsync(oldPath, ct);
        }

        Product loaded = (await LoadProductWithDetailsAsync(product.Id, asNoTracking: true, ct))!;
        return MapProductDto(loaded);
    }

    private Task<Product?> LoadProductWithDetailsAsync(Guid id, bool asNoTracking, CancellationToken ct)
    {
        IQueryable<Product> q = db.Products
            .AsSplitQuery()
            .Include(p => p.Category)
            .Include(p => p.Images)
            .Include(p => p.ProductPhoneBrands)
                .ThenInclude(pb => pb.PhoneBrand);

        if (asNoTracking)
        {
            q = q.AsNoTracking();
        }

        return q.FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    private static AdminProductDto MapProductDto(Product product)
    {
        string? primaryImageUrl = product.Images
            .OrderByDescending(i => i.IsPrimary)
            .ThenBy(i => i.SortOrder)
            .Select(i => i.FilePath)
            .FirstOrDefault();

        IReadOnlyList<ProductBrandSummaryDto> brands = product.ProductPhoneBrands
            .Select(pb => pb.PhoneBrand)
            .OrderBy(b => b.DisplayOrder)
            .ThenBy(b => b.Name)
            .Select(b => new ProductBrandSummaryDto(b.Id, b.Name, b.Slug))
            .ToList();

        return new AdminProductDto(
            product.Id,
            product.CategoryId,
            product.Category.Name,
            product.Code,
            product.Name,
            product.Description,
            product.Specifications,
            product.Price,
            product.IsActive,
            primaryImageUrl,
            brands,
            product.CreatedAt,
            product.UpdatedAt);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
