using System.Globalization;
using B2B.Application.Catalog;
using B2B.Application.Common;
using B2B.Application.Interfaces;
using B2B.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace B2B.Infrastructure.Services;

public sealed class CatalogBrowseService(IB2BDbContext db) : ICatalogBrowseService
{
    private static readonly CompareInfo TrCompare = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;

    public async Task<CatalogFilterOptionsDto> GetFilterOptionsAsync(CancellationToken ct = default)
    {
        List<ProductBrandSummaryDto> brands = await db.PhoneBrands
            .AsNoTracking()
            .Where(b => b.IsActive)
            .OrderBy(b => b.DisplayOrder)
            .ThenBy(b => b.Name)
            .Select(b => new ProductBrandSummaryDto(b.Id, b.Name, b.Slug))
            .ToListAsync(ct);

        List<CatalogCategoryOptionDto> categories = await db.ProductCategories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new CatalogCategoryOptionDto(
                c.Id,
                c.Name,
                c.Slug,
                c.Products.Count(p => p.IsActive)))
            .ToListAsync(ct);

        List<decimal> activePrices = await db.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .Select(p => p.Price)
            .ToListAsync(ct);

        decimal minPrice = activePrices.Count > 0 ? activePrices.Min() : 0m;
        decimal maxPrice = activePrices.Count > 0 ? activePrices.Max() : 0m;

        return new CatalogFilterOptionsDto(brands, categories, minPrice, maxPrice);
    }

    public async Task<PagedResult<CatalogProductDto>> SearchProductsAsync(
        CatalogProductQuery query,
        bool includeInactiveAllowed,
        CancellationToken ct = default)
    {
        int pageSize = PagedResult<CatalogProductDto>.NormalizePageSize(query.PageSize);
        int requestedPage = Math.Max(1, query.Page);

        IQueryable<Product> q = db.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.Category)
            .Include(p => p.Images)
            .Include(p => p.ProductPhoneBrands)
                .ThenInclude(pb => pb.PhoneBrand);

        if (!includeInactiveAllowed)
        {
            q = q.Where(p => p.IsActive);
        }
        else if (query.IsActive.HasValue)
        {
            bool activeFlag = query.IsActive.Value;
            q = q.Where(p => p.IsActive == activeFlag);
        }

        if (query.CategoryId.HasValue)
        {
            int catId = query.CategoryId.Value;
            q = q.Where(p => p.CategoryId == catId);
        }

        if (query.BrandIds is { Count: > 0 })
        {
            List<int> distinctBrandIds = query.BrandIds.Where(id => id > 0).Distinct().ToList();
            if (distinctBrandIds.Count > 0)
            {
                q = q.Where(p => p.ProductPhoneBrands.Any(pb => distinctBrandIds.Contains(pb.PhoneBrandId)));
            }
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

        List<Product> candidates = await q.ToListAsync(ct);

        IEnumerable<Product> filtered = candidates;
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string[] tokens = query.Search
                .Trim()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            filtered = filtered.Where(p => tokens.All(token => MatchesTurkishToken(p, token)));
        }

        IOrderedEnumerable<Product> ordered = (query.SortBy?.Trim().ToLowerInvariant()) switch
        {
            "price_asc" => filtered.OrderBy(p => p.Price).ThenBy(p => p.Name),
            "price_desc" => filtered.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
            "name_asc" => filtered.OrderBy(p => p.Name).ThenBy(p => p.Code),
            "code_asc" => filtered.OrderBy(p => p.Code),
            _ => filtered.OrderByDescending(p => p.UpdatedAt).ThenBy(p => p.Code)
        };

        List<Product> allMatched = ordered.ToList();
        int totalCount = allMatched.Count;
        int totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);
        int page = requestedPage > totalPages ? totalPages : requestedPage;

        List<CatalogProductDto> items = allMatched
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapDto)
            .ToList();

        return new PagedResult<CatalogProductDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<CatalogProductDto> GetProductDetailAsync(
        Guid productId,
        bool includeInactiveAllowed,
        CancellationToken ct = default)
    {
        Product? product = await db.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.Category)
            .Include(p => p.Images)
            .Include(p => p.ProductPhoneBrands)
                .ThenInclude(pb => pb.PhoneBrand)
            .FirstOrDefaultAsync(p => p.Id == productId, ct);

        if (product is null || (!includeInactiveAllowed && !product.IsActive))
        {
            throw new KeyNotFoundException("Ürün bulunamadı.");
        }

        return MapDto(product);
    }

    private static bool MatchesTurkishToken(Product p, string token) =>
        TrCompare.IndexOf(p.Code, token, CompareOptions.IgnoreCase) >= 0 ||
        TrCompare.IndexOf(p.Name, token, CompareOptions.IgnoreCase) >= 0 ||
        (p.Description is not null && TrCompare.IndexOf(p.Description, token, CompareOptions.IgnoreCase) >= 0) ||
        (p.Specifications is not null && TrCompare.IndexOf(p.Specifications, token, CompareOptions.IgnoreCase) >= 0) ||
        TrCompare.IndexOf(p.Category.Name, token, CompareOptions.IgnoreCase) >= 0 ||
        p.ProductPhoneBrands.Any(pb => TrCompare.IndexOf(pb.PhoneBrand.Name, token, CompareOptions.IgnoreCase) >= 0);

    private static CatalogProductDto MapDto(Product product)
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

        return new CatalogProductDto(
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
            brands);
    }
}
