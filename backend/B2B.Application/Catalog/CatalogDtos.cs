using System.ComponentModel.DataAnnotations;

namespace B2B.Application.Catalog;

public sealed record PhoneBrandDto(
    int Id,
    string Name,
    string Slug,
    int DisplayOrder,
    bool IsActive,
    int ProductCount);

public sealed class SavePhoneBrandRequest
{
    [Required(ErrorMessage = "Marka adı zorunludur.")]
    [MaxLength(80, ErrorMessage = "Marka adı en fazla 80 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [Range(0, 9999, ErrorMessage = "Sıra numarası 0 ile 9999 arasında olmalıdır.")]
    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed record ProductCategoryDto(
    int Id,
    string Name,
    string Slug,
    bool IsActive,
    int ProductCount);

public sealed class SaveProductCategoryRequest
{
    [Required(ErrorMessage = "Kategori adı zorunludur.")]
    [MaxLength(100, ErrorMessage = "Kategori adı en fazla 100 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

public sealed record UpdateActiveStatusRequest(bool IsActive);

public sealed record ProductBrandSummaryDto(int Id, string Name, string Slug);

public sealed record AdminProductDto(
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
    IReadOnlyList<ProductBrandSummaryDto> Brands,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed class AdminProductQuery
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public int? BrandId { get; set; }
    public bool? IsActive { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class SaveProductRequest
{
    [Required(ErrorMessage = "Ürün kodu zorunludur.")]
    [MaxLength(60, ErrorMessage = "Ürün kodu en fazla 60 karakter olabilir.")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ürün adı zorunludur.")]
    [MaxLength(200, ErrorMessage = "Ürün adı en fazla 200 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir kategori seçilmelidir.")]
    public int CategoryId { get; set; }

    [MaxLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    public string? Description { get; set; }

    [MaxLength(2000, ErrorMessage = "Ürün özellikleri en fazla 2000 karakter olabilir.")]
    public string? Specifications { get; set; }

    [Range(typeof(decimal), "0.01", "99999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Ürün fiyatı 0'dan büyük olmalıdır.")]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;

    [Required(ErrorMessage = "En az bir telefon markası seçilmelidir.")]
    [MinLength(1, ErrorMessage = "En az bir telefon markası seçilmelidir.")]
    public List<int> PhoneBrandIds { get; set; } = new();
}
