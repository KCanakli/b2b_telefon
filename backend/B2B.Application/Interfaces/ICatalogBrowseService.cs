using B2B.Application.Catalog;
using B2B.Application.Common;

namespace B2B.Application.Interfaces;

public interface ICatalogBrowseService
{
    Task<CatalogFilterOptionsDto> GetFilterOptionsAsync(CancellationToken ct = default);

    Task<PagedResult<CatalogProductDto>> SearchProductsAsync(
        CatalogProductQuery query,
        bool includeInactiveAllowed,
        CancellationToken ct = default);

    Task<CatalogProductDto> GetProductDetailAsync(
        Guid productId,
        bool includeInactiveAllowed,
        CancellationToken ct = default);
}
