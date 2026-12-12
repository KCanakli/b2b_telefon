using B2B.Application.Catalog;
using B2B.Application.Common;
using B2B.Domain.Entities;
using B2B.Infrastructure.Persistence;
using B2B.Infrastructure.Security;
using B2B.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace B2B.Tests;

public class CatalogBrowseServiceTests
{
    private static async Task<(B2BDbContext Db, SqliteConnection Conn, CatalogBrowseService Service)> CreateContextAsync()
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

        return (db, conn, new CatalogBrowseService(db));
    }

    [Fact]
    public async Task Search_SamsungBrandAndTurkishMultiWordQuery_ReturnsExactMatches()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        CatalogFilterOptionsDto filters = await service.GetFilterOptionsAsync();
        int samsungId = filters.Brands.First(b => b.Slug == "samsung").Id;

        PagedResult<CatalogProductDto> viaBrandFilter = await service.SearchProductsAsync(
            new CatalogProductQuery
            {
                BrandIds = [samsungId],
                Search = "Şarj Soket USB-C",
                PageSize = 20
            },
            includeInactiveAllowed: false);

        Assert.Equal(2, viaBrandFilter.TotalCount);
        Assert.All(viaBrandFilter.Items, p => Assert.StartsWith("B2B-SARJ-", p.Code));

        // Tek metin aramasıyla marka adı da eşleşebilmeli
        PagedResult<CatalogProductDto> viaTextOnly = await service.SearchProductsAsync(
            new CatalogProductQuery
            {
                Search = "Samsung Şarj Soket USB-C",
                PageSize = 20
            },
            includeInactiveAllowed: false);

        Assert.Equal(2, viaTextOnly.TotalCount);
    }

    [Fact]
    public async Task Search_PriceRangeAndSorting_WorksForAscAndDesc()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        PagedResult<CatalogProductDto> asc = await service.SearchProductsAsync(
            new CatalogProductQuery
            {
                MinPrice = 100m,
                MaxPrice = 500m,
                SortBy = "price_asc",
                PageSize = 50
            },
            includeInactiveAllowed: false);

        Assert.True(asc.TotalCount > 0);
        Assert.All(asc.Items, p => Assert.InRange(p.Price, 100m, 500m));
        for (int i = 1; i < asc.Items.Count; i++)
        {
            Assert.True(asc.Items[i - 1].Price <= asc.Items[i].Price);
        }

        PagedResult<CatalogProductDto> desc = await service.SearchProductsAsync(
            new CatalogProductQuery
            {
                MinPrice = 100m,
                MaxPrice = 500m,
                SortBy = "price_desc",
                PageSize = 50
            },
            includeInactiveAllowed: false);

        Assert.Equal(asc.TotalCount, desc.TotalCount);
        for (int i = 1; i < desc.Items.Count; i++)
        {
            Assert.True(desc.Items[i - 1].Price >= desc.Items[i].Price);
        }
    }

    [Fact]
    public async Task Search_DealerCannotSeeInactiveProducts_EvenWhenRequested()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Product first = await db.Products.FirstAsync();
        first.IsActive = false;
        await db.SaveChangesAsync();

        PagedResult<CatalogProductDto> dealerView = await service.SearchProductsAsync(
            new CatalogProductQuery { IsActive = false, PageSize = 50 },
            includeInactiveAllowed: false);

        Assert.Equal(23, dealerView.TotalCount);
        Assert.DoesNotContain(dealerView.Items, p => p.Id == first.Id);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.GetProductDetailAsync(first.Id, includeInactiveAllowed: false));
    }

    [Fact]
    public async Task Search_AdminCanFilterInactiveProducts()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Product first = await db.Products.FirstAsync();
        first.IsActive = false;
        await db.SaveChangesAsync();

        PagedResult<CatalogProductDto> adminInactive = await service.SearchProductsAsync(
            new CatalogProductQuery { IsActive = false, PageSize = 20 },
            includeInactiveAllowed: true);

        Assert.Single(adminInactive.Items);
        Assert.Equal(first.Id, adminInactive.Items[0].Id);

        CatalogProductDto detail = await service.GetProductDetailAsync(first.Id, includeInactiveAllowed: true);
        Assert.False(detail.IsActive);
    }

    [Fact]
    public async Task Search_PaginationSupports20_50_100_AndClampsOutOfRangePage()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        PagedResult<CatalogProductDto> p20Out = await service.SearchProductsAsync(
            new CatalogProductQuery { Page = 99, PageSize = 20 },
            includeInactiveAllowed: false);

        Assert.Equal(24, p20Out.TotalCount);
        Assert.Equal(2, p20Out.TotalPages);
        Assert.Equal(2, p20Out.Page);
        Assert.Equal(4, p20Out.Items.Count);

        PagedResult<CatalogProductDto> p100 = await service.SearchProductsAsync(
            new CatalogProductQuery { Page = 1, PageSize = 100 },
            includeInactiveAllowed: false);

        Assert.Equal(100, p100.PageSize);
        Assert.Equal(24, p100.Items.Count);
        Assert.Equal(1, p100.TotalPages);
    }

    [Fact]
    public async Task GetFilterOptions_ReturnsActiveBrandsCategoriesAndPriceBounds()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        CatalogFilterOptionsDto opts = await service.GetFilterOptionsAsync();

        Assert.Equal(8, opts.Brands.Count);
        Assert.Equal(4, opts.Categories.Count);
        Assert.True(opts.MinCatalogPrice > 0m);
        Assert.True(opts.MaxCatalogPrice > opts.MinCatalogPrice);
    }
}
