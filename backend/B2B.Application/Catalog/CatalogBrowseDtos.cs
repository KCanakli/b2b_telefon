namespace B2B.Application.Catalog;

public sealed record CatalogCategoryOptionDto(
    int Id,
    string Name,
    string Slug,
    int ProductCount);

public sealed record CatalogFilterOptionsDto(
    IReadOnlyList<ProductBrandSummaryDto> Brands,
    IReadOnlyList<CatalogCategoryOptionDto> Categories,
    decimal MinCatalogPrice,
    decimal MaxCatalogPrice);

public sealed record CatalogProductDto(
    Guid Id,
    int CategoryId,
    string CategoryName,
    string Code,
    string Name,
    string? Description,
    string? Specifications,
    decimal Price,
    bool IsActive,
    string? PrimaryImageUrl,
    IReadOnlyList<ProductBrandSummaryDto> Brands);

public sealed class CatalogProductQuery
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public List<int>? BrandIds { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool? IsActive { get; set; }
    public string? SortBy { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
