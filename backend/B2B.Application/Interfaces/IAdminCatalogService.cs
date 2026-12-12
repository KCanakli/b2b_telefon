using B2B.Application.Catalog;
using B2B.Application.Common;

namespace B2B.Application.Interfaces;

public interface IAdminCatalogService
{
    Task<IReadOnlyList<PhoneBrandDto>> GetBrandsAsync(CancellationToken ct = default);
    Task<PhoneBrandDto> CreateBrandAsync(SavePhoneBrandRequest request, CancellationToken ct = default);
    Task<PhoneBrandDto> UpdateBrandAsync(int id, SavePhoneBrandRequest request, CancellationToken ct = default);
    Task<PhoneBrandDto> SetBrandStatusAsync(int id, bool isActive, CancellationToken ct = default);

    Task<IReadOnlyList<ProductCategoryDto>> GetCategoriesAsync(CancellationToken ct = default);
    Task<ProductCategoryDto> CreateCategoryAsync(SaveProductCategoryRequest request, CancellationToken ct = default);
    Task<ProductCategoryDto> UpdateCategoryAsync(int id, SaveProductCategoryRequest request, CancellationToken ct = default);
    Task<ProductCategoryDto> SetCategoryStatusAsync(int id, bool isActive, CancellationToken ct = default);

    Task<PagedResult<AdminProductDto>> GetProductsAsync(AdminProductQuery query, CancellationToken ct = default);
    Task<AdminProductDto> GetProductByIdAsync(Guid id, CancellationToken ct = default);
    Task<AdminProductDto> CreateProductAsync(SaveProductRequest request, CancellationToken ct = default);
    Task<AdminProductDto> UpdateProductAsync(Guid id, SaveProductRequest request, CancellationToken ct = default);
    Task<AdminProductDto> SetProductStatusAsync(Guid id, bool isActive, CancellationToken ct = default);
    Task DeleteProductAsync(Guid id, CancellationToken ct = default);

    Task<AdminProductDto> UploadProductImageAsync(
        Guid productId,
        Stream content,
        string fileName,
        string contentType,
        long length,
        CancellationToken ct = default);

    Task<AdminProductDto> DeleteProductImageAsync(Guid productId, CancellationToken ct = default);
}
