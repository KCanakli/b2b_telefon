using B2B.Application.Admin;
using B2B.Application.Carts;
using B2B.Application.Catalog;
using B2B.Application.Common;
using B2B.Application.Dealers;
using B2B.Application.Orders;
using B2B.Application.Shipments;
using B2B.Domain.Constants;
using B2B.Domain.Entities;
using B2B.Domain.Enums;
using B2B.Infrastructure.Cargo;
using B2B.Infrastructure.Persistence;
using B2B.Infrastructure.Security;
using B2B.Infrastructure.Services;
using B2B.Infrastructure.Storage;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace B2B.Tests;

public class EndToEndFlowAndSecurityTests
{
    private sealed record TestHarness(
        B2BDbContext Db,
        SqliteConnection Conn,
        string TempRoot,
        AdminCatalogService AdminCatalog,
        AdminDealerService AdminDealers,
        CatalogBrowseService CatalogBrowse,
        DealerCartService CartService,
        DealerDashboardService DealerDashboard,
        OrderService OrderService,
        ShipmentService ShipmentService) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await Conn.DisposeAsync();
            if (Directory.Exists(TempRoot))
            {
                Directory.Delete(TempRoot, recursive: true);
            }
        }
    }

    private static async Task<TestHarness> CreateHarnessAsync()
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

        string tempRoot = Path.Combine(Path.GetTempPath(), $"b2b_e2e_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);

        var storage = new LocalImageStorageService(Options.Create(new ImageStorageOptions
        {
            WebRootPath = tempRoot,
            MaxFileSizeBytes = 5 * 1024 * 1024,
            MaxDimensionPx = 1200
        }));

        var templateProvider = new TemplateCargoTrackingProvider();
        var resolver = new CargoTrackingProviderResolver([templateProvider]);
        var orderService = new OrderService(db, templateProvider);

        return new TestHarness(
            db,
            conn,
            tempRoot,
            new AdminCatalogService(db, storage),
            new AdminDealerService(db, hasher),
            new CatalogBrowseService(db),
            new DealerCartService(db),
            new DealerDashboardService(db, templateProvider),
            orderService,
            new ShipmentService(db, resolver, orderService));
    }

    [Fact]
    public async Task FullB2BLifecycle_AdminCreatesBrandProductDealer_DealerOrders_AdminShipsAndCompletes()
    {
        await using TestHarness h = await CreateHarnessAsync();

        User admin = await h.Db.Users.Include(u => u.Role).FirstAsync(u => u.Role.Name == RoleNames.Admin);
        ProductCategoryDto category = (await h.AdminCatalog.GetCategoriesAsync()).First();
        CargoCompanyDto cargo = (await h.ShipmentService.GetCargoCompaniesAsync(onlyActive: true)).First();

        // 1. Admin yeni marka, yeni ürün ve yeni bayi oluşturur
        PhoneBrandDto brand = await h.AdminCatalog.CreateBrandAsync(new SavePhoneBrandRequest
        {
            Name = "Nothing",
            DisplayOrder = 25,
            IsActive = true
        });

        AdminProductDto product = await h.AdminCatalog.CreateProductAsync(new SaveProductRequest
        {
            Code = "E2E-NTG-USB",
            Name = "Nothing Phone USB-C Hızlı Şarj Soketi",
            CategoryId = category.Id,
            Description = "Orijinal flex uyumlu modül",
            Specifications = "USB-C, 65W PD uyumlu",
            Price = 425.50m,
            IsActive = true,
            PhoneBrandIds = [brand.Id]
        });

        AdminDealerDto dealer = await h.AdminDealers.CreateDealerAsync(new CreateDealerRequest
        {
            Email = "e2ebayi@b2btelefon.com",
            Password = "StrongPassword123!",
            FullName = "Mehmet Kaya",
            CompanyName = "Anadolu İletişim A.Ş.",
            City = "Ankara"
        });

        // 2. Bayi katalogda Türkçe çoklu kelime aramasıyla ürünü bulur
        PagedResult<CatalogProductDto> searchResult = await h.CatalogBrowse.SearchProductsAsync(
            new CatalogProductQuery
            {
                Search = "şarj soketi usb-c",
                BrandIds = [brand.Id],
                Page = 1,
                PageSize = 20
            },
            includeInactiveAllowed: false);

        CatalogProductDto foundProduct = Assert.Single(searchResult.Items);
        Assert.Equal(product.Id, foundProduct.Id);
        Assert.Equal(425.50m, foundProduct.Price);

        // 3. Bayi sepete ekler, miktar günceller ve siparişi oluşturur
        await h.CartService.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = product.Id, Quantity = 2 });
        CartDto updatedCart = await h.CartService.UpdateItemQuantityAsync(
            dealer.Id,
            product.Id,
            5);
        Assert.Equal(2127.50m, updatedCart.TotalAmount);

        OrderDetailDto createdOrder = await h.OrderService.CreateOrderFromCartAsync(
            dealer.Id,
            dealer.UserId,
            new CreateOrderRequest { DealerNote = "Hızlı gönderim lütfen" });

        Assert.Equal(2127.50m, createdOrder.TotalAmount);
        Assert.Equal((int)OrderStatus.New, createdOrder.StatusCode);

        // 4. Admin ürün fiyatını değiştirir; geçmiş sipariş snapshot'ı korunmalıdır
        await h.AdminCatalog.UpdateProductAsync(product.Id, new SaveProductRequest
        {
            Code = product.Code,
            Name = "Nothing Phone Şarj Soketi V2",
            CategoryId = category.Id,
            Price = 799.00m,
            IsActive = true,
            PhoneBrandIds = [brand.Id]
        });

        // 5. Admin sipariş durumunu ilerletir, kargo girer ve tamamlar
        await h.OrderService.UpdateOrderStatusAsync(
            createdOrder.Id,
            admin.Id,
            new UpdateOrderStatusRequest { NewStatus = (int)OrderStatus.Approved, Note = "Ödeme onaylandı" });

        await h.OrderService.UpdateOrderStatusAsync(
            createdOrder.Id,
            admin.Id,
            new UpdateOrderStatusRequest { NewStatus = (int)OrderStatus.Preparing, Note = "Depo hazırlıyor" });

        OrderDetailDto shippedOrder = await h.ShipmentService.UpsertOrderShipmentAsync(
            createdOrder.Id,
            admin.Id,
            new UpsertShipmentRequest
            {
                CargoCompanyId = cargo.Id,
                TrackingNumber = "E2E-TRK-987654",
                Description = "Ankara şube çıkışı",
                MarkOrderAsShipped = true
            });

        Assert.Equal((int)OrderStatus.Shipped, shippedOrder.StatusCode);
        Assert.NotNull(shippedOrder.Shipment);
        Assert.StartsWith("https://", shippedOrder.Shipment!.TrackingUrl);
        Assert.Contains("E2E-TRK-987654", shippedOrder.Shipment.TrackingUrl);

        OrderDetailDto completedOrder = await h.OrderService.UpdateOrderStatusAsync(
            createdOrder.Id,
            admin.Id,
            new UpdateOrderStatusRequest { NewStatus = (int)OrderStatus.Completed, Note = "Teslim edildi" });

        // 6. Bayi dashboard ve detay ekranında tüm veriler tutarlı görünür
        DealerDashboardDto dashboard = await h.DealerDashboard.GetDashboardAsync(dealer.Id);
        Assert.Equal(1, dashboard.TotalOrders);
        Assert.Equal(1, dashboard.CompletedOrders);
        Assert.Equal(0, dashboard.OpenOrdersCount);
        Assert.Equal(2127.50m, dashboard.TotalOrderAmount);
        Assert.Equal(0, dashboard.CartItemCount);

        DealerRecentOrderDto recent = Assert.Single(dashboard.RecentOrders);
        Assert.Equal(completedOrder.OrderNumber, recent.OrderNumber);
        Assert.Equal("E2E-TRK-987654", recent.TrackingNumber);

        OrderDetailDto dealerView = await h.OrderService.GetDealerOrderDetailAsync(dealer.Id, createdOrder.Id);
        Assert.Equal(425.50m, dealerView.Items[0].UnitPrice);
        Assert.Equal("Nothing Phone USB-C Hızlı Şarj Soketi", dealerView.Items[0].ProductName);
        Assert.Equal(5, dealerView.StatusHistory.Count);
    }

    [Fact]
    public async Task Security_CrossDealerIsolation_AndDeactivatedDealerRevocation_EnforcedEndToEnd()
    {
        await using TestHarness h = await CreateHarnessAsync();

        List<Dealer> dealers = await h.Db.Dealers.Include(d => d.User).OrderBy(d => d.CreatedAt).Take(2).ToListAsync();
        Dealer dealer1 = dealers[0];
        Dealer dealer2 = dealers[1];
        Product product = await h.Db.Products.FirstAsync(p => p.IsActive);

        // Bayi 1 aktif oturum token'ı ve sipariş oluşturur
        h.Db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = dealer1.UserId,
            TokenHash = "hash_" + Guid.NewGuid().ToString("N"),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(7),
            CreatedAtUtc = DateTime.UtcNow
        });
        await h.Db.SaveChangesAsync();

        await h.CartService.AddItemAsync(dealer1.Id, new AddCartItemRequest { ProductId = product.Id, Quantity = 3 });
        OrderDetailDto dealer1Order = await h.OrderService.CreateOrderFromCartAsync(
            dealer1.Id,
            dealer1.UserId,
            new CreateOrderRequest());

        // IDOR testi: Bayi 2 kendi sepeti temiz iken Bayi 1 siparişine erişemez
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            h.OrderService.GetDealerOrderDetailAsync(dealer2.Id, dealer1Order.Id));

        CartDto dealer2Cart = await h.CartService.GetCartAsync(dealer2.Id);
        Assert.Empty(dealer2Cart.Items);

        PagedResult<OrderListItemDto> dealer2Orders = await h.OrderService.GetDealerOrdersAsync(
            dealer2.Id,
            new DealerOrderQuery { Group = "all", Page = 1, PageSize = 50 });
        Assert.DoesNotContain(dealer2Orders.Items, o => o.Id == dealer1Order.Id);

        // Pasife alınmadan önce sepete ürün eklenir; pasife alındıktan sonra hiçbir işlem yapılamaz
        await h.CartService.AddItemAsync(dealer1.Id, new AddCartItemRequest { ProductId = product.Id, Quantity = 1 });

        // Admin Bayi 1'i pasife alınca token'ları anında iptal olur ve işlem yapamaz
        await h.AdminDealers.SetDealerStatusAsync(dealer1.Id, isActive: false);

        bool hasActiveRefreshTokens = await h.Db.RefreshTokens
            .AnyAsync(rt => rt.UserId == dealer1.UserId && rt.RevokedAtUtc == null);
        Assert.False(hasActiveRefreshTokens);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            h.CartService.AddItemAsync(dealer1.Id, new AddCartItemRequest { ProductId = product.Id, Quantity = 1 }));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            h.OrderService.CreateOrderFromCartAsync(dealer1.Id, dealer1.UserId, new CreateOrderRequest()));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            h.DealerDashboard.GetDashboardAsync(dealer1.Id));
    }

    [Fact]
    public async Task Performance_SplitQueryAndLargeCatalogPagination_AccurateAcross20_50_100()
    {
        await using TestHarness h = await CreateHarnessAsync();

        ProductCategory category = await h.Db.ProductCategories.FirstAsync();
        List<PhoneBrand> brands = await h.Db.PhoneBrands.OrderBy(b => b.Id).Take(3).ToListAsync();
        DateTime now = DateTime.UtcNow;

        for (int i = 1; i <= 65; i++)
        {
            var prod = new Product
            {
                Id = Guid.NewGuid(),
                CategoryId = category.Id,
                Code = $"PERF-{i:D3}",
                Name = $"Performans Test Parçası {i:D3}",
                Description = "Yüksek hacimli katalog testi",
                Specifications = "SplitQuery doğrulama",
                Price = 100m + i * 10m,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now.AddSeconds(i)
            };

            foreach (PhoneBrand b in brands)
            {
                prod.ProductPhoneBrands.Add(new ProductPhoneBrand
                {
                    ProductId = prod.Id,
                    PhoneBrandId = b.Id
                });
            }

            h.Db.Products.Add(prod);
        }

        await h.Db.SaveChangesAsync();

        int totalActiveCount = await h.Db.Products.CountAsync(p => p.IsActive);
        Assert.True(totalActiveCount >= 89);

        // PageSize = 20 -> Son sayfada kalan adet doğru hesaplanmalı
        PagedResult<CatalogProductDto> pageSize20First = await h.CatalogBrowse.SearchProductsAsync(
            new CatalogProductQuery { Page = 1, PageSize = 20 },
            includeInactiveAllowed: false);
        Assert.Equal(totalActiveCount, pageSize20First.TotalCount);
        Assert.Equal(20, pageSize20First.Items.Count);
        Assert.Equal((int)Math.Ceiling(totalActiveCount / 20.0), pageSize20First.TotalPages);

        // PageSize = 50 -> 2. sayfada geri kalan öğeler
        PagedResult<CatalogProductDto> pageSize50Second = await h.CatalogBrowse.SearchProductsAsync(
            new CatalogProductQuery { Page = 2, PageSize = 50 },
            includeInactiveAllowed: false);
        Assert.Equal(totalActiveCount - 50, pageSize50Second.Items.Count);

        // PageSize = 100 -> tüm ürünler tek sayfada
        PagedResult<CatalogProductDto> pageSize100All = await h.CatalogBrowse.SearchProductsAsync(
            new CatalogProductQuery { Page = 1, PageSize = 100 },
            includeInactiveAllowed: false);
        Assert.Equal(totalActiveCount, pageSize100All.Items.Count);
        Assert.Equal(1, pageSize100All.TotalPages);

        // Geçersiz PageSize (ör. 77) güvenli şekilde 20'ye normalize edilmeli
        PagedResult<CatalogProductDto> normalizedPage = await h.CatalogBrowse.SearchProductsAsync(
            new CatalogProductQuery { Page = 1, PageSize = 77 },
            includeInactiveAllowed: false);
        Assert.Equal(20, normalizedPage.PageSize);
        Assert.Equal(20, normalizedPage.Items.Count);

        // Çoklu kriter filtresi: Marka + Fiyat aralığı + Arama
        PagedResult<CatalogProductDto> filtered = await h.CatalogBrowse.SearchProductsAsync(
            new CatalogProductQuery
            {
                Search = "Performans Parçası",
                BrandIds = [brands[0].Id],
                MinPrice = 200m,
                MaxPrice = 350m,
                SortBy = "price_asc",
                Page = 1,
                PageSize = 50
            },
            includeInactiveAllowed: false);

        Assert.Equal(16, filtered.TotalCount); // 100+10*10=200 .. 100+10*25=350 -> 16 adet
        Assert.Equal(200m, filtered.Items[0].Price);
        Assert.Equal(350m, filtered.Items[^1].Price);
    }
}
