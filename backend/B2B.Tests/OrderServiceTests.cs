using B2B.Application.Carts;
using B2B.Application.Common;
using B2B.Application.Orders;
using B2B.Domain.Constants;
using B2B.Domain.Entities;
using B2B.Domain.Enums;
using B2B.Infrastructure.Cargo;
using B2B.Infrastructure.Persistence;
using B2B.Infrastructure.Security;
using B2B.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace B2B.Tests;

public class OrderServiceTests
{
    private static async Task<(
        B2BDbContext Db,
        SqliteConnection Conn,
        DealerCartService CartService,
        OrderService OrderService)> CreateContextAsync()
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

        return (db, conn, new DealerCartService(db), new OrderService(db, new TemplateCargoTrackingProvider()));
    }

    [Fact]
    public async Task CreateOrderFromCart_FreezesSnapshots_CreatesHistory_AndClearsCart()
    {
        var (db, conn, cartService, orderService) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Dealer dealer = await db.Dealers.Include(d => d.User).FirstAsync(d => d.User.Email == "bayi1@b2btelefon.com");
        Product product = await db.Products.OrderBy(p => p.Code).FirstAsync();
        decimal originalPrice = product.Price;
        string originalName = product.Name;

        await cartService.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = product.Id, Quantity = 4 });

        OrderDetailDto created = await orderService.CreateOrderFromCartAsync(
            dealer.Id,
            dealer.UserId,
            new CreateOrderRequest { DealerNote = "Acil sevkiyat" });

        Assert.StartsWith("ORD-", created.OrderNumber);
        Assert.Equal((int)OrderStatus.New, created.StatusCode);
        Assert.Equal(originalPrice * 4, created.TotalAmount);
        Assert.Single(created.Items);
        Assert.Single(created.StatusHistory);
        Assert.Equal("Acil sevkiyat", created.DealerNote);

        // Sepet boşalmış olmalı
        CartDto emptyCart = await cartService.GetCartAsync(dealer.Id);
        Assert.Equal(0, emptyCart.TotalItemCount);

        // Ürün adı ve fiyatı sonradan değişse de sipariş detayında eski fiyat ve ad korunmalı
        product.Name = "Tamamen Değişmiş Ürün";
        product.Price = originalPrice + 1000m;
        await db.SaveChangesAsync();

        OrderDetailDto reloaded = await orderService.GetDealerOrderDetailAsync(dealer.Id, created.Id);
        Assert.Equal(originalName, reloaded.Items[0].ProductName);
        Assert.Equal(originalPrice, reloaded.Items[0].UnitPrice);
        Assert.Equal(originalPrice * 4, reloaded.TotalAmount);
    }

    [Fact]
    public async Task CreateOrderFromCart_RejectsEmptyCart_AndInactiveProduct()
    {
        var (db, conn, cartService, orderService) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Dealer dealer = await db.Dealers.FirstAsync();
        Product product = await db.Products.FirstAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            orderService.CreateOrderFromCartAsync(dealer.Id, dealer.UserId, new CreateOrderRequest()));

        await cartService.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = product.Id, Quantity = 2 });
        product.IsActive = false;
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            orderService.CreateOrderFromCartAsync(dealer.Id, dealer.UserId, new CreateOrderRequest()));
    }

    [Fact]
    public async Task DealerOrders_EnforcesStrictIdorIsolation_AndSixGroupFilters()
    {
        var (db, conn, _, orderService) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Dealer d1 = await db.Dealers.Include(d => d.User).FirstAsync(d => d.User.Email == "bayi1@b2btelefon.com");
        Dealer d2 = await db.Dealers.Include(d => d.User).FirstAsync(d => d.User.Email == "bayi2@b2btelefon.com");

        PagedResult<OrderListItemDto> d1All = await orderService.GetDealerOrdersAsync(d1.Id, new DealerOrderQuery { Group = "all" });
        Assert.Equal(4, d1All.TotalCount);
        Assert.All(d1All.Items, o => Assert.Equal(d1.Id, o.DealerId));

        // IDOR: bayi2, bayi1'in sipariş detayını okuyamamalı
        Guid d1OrderId = d1All.Items[0].Id;
        await Assert.ThrowsAsync<KeyNotFoundException>(() => orderService.GetDealerOrderDetailAsync(d2.Id, d1OrderId));

        PagedResult<OrderListItemDto> d1NewGroup = await orderService.GetDealerOrdersAsync(d1.Id, new DealerOrderQuery { Group = "new" });
        PagedResult<OrderListItemDto> d1Shipped = await orderService.GetDealerOrdersAsync(d1.Id, new DealerOrderQuery { Group = "shipped" });
        PagedResult<OrderListItemDto> d1Completed = await orderService.GetDealerOrdersAsync(d1.Id, new DealerOrderQuery { Group = "completed" });
        PagedResult<OrderListItemDto> d2Preparing = await orderService.GetDealerOrdersAsync(d2.Id, new DealerOrderQuery { Group = "preparing" });
        PagedResult<OrderListItemDto> d2Cancelled = await orderService.GetDealerOrdersAsync(d2.Id, new DealerOrderQuery { Group = "cancelled" });

        Assert.Equal(2, d1NewGroup.TotalCount);
        Assert.Equal(1, d1Shipped.TotalCount);
        Assert.Equal(1, d1Completed.TotalCount);
        Assert.Equal(1, d2Preparing.TotalCount);
        Assert.Equal(1, d2Cancelled.TotalCount);
    }

    [Fact]
    public async Task AdminUpdateStatus_UpdatesOrder_AppendsHistory_AndRejectsDuplicateStatus()
    {
        var (db, conn, _, orderService) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        User admin = await db.Users.Include(u => u.Role).FirstAsync(u => u.Role.Name == RoleNames.Admin);
        Order newOrder = await db.Orders.FirstAsync(o => o.Status == OrderStatus.New);

        OrderDetailDto updated = await orderService.UpdateOrderStatusAsync(
            newOrder.Id,
            admin.Id,
            new UpdateOrderStatusRequest { NewStatus = (int)OrderStatus.Preparing, Note = "Depo sırasına alındı" });

        Assert.Equal((int)OrderStatus.Preparing, updated.StatusCode);
        Assert.Equal(2, updated.StatusHistory.Count);
        Assert.Equal((int)OrderStatus.New, updated.StatusHistory[0].OldStatusCode);
        Assert.Equal((int)OrderStatus.Preparing, updated.StatusHistory[0].NewStatusCode);
        Assert.Equal("Depo sırasına alındı", updated.StatusHistory[0].Note);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            orderService.UpdateOrderStatusAsync(newOrder.Id, admin.Id, new UpdateOrderStatusRequest
            {
                NewStatus = (int)OrderStatus.Preparing
            }));
    }

    [Fact]
    public async Task AdminOrders_FiltersByStatusSearchAndOpenFlag()
    {
        var (db, conn, _, orderService) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        PagedResult<OrderListItemDto> openOrders = await orderService.GetAdminOrdersAsync(new AdminOrderQuery
        {
            OnlyOpen = true,
            PageSize = 20
        });
        Assert.Equal(5, openOrders.TotalCount);
        Assert.All(openOrders.Items, o => Assert.True(o.IsOpen));

        PagedResult<OrderListItemDto> yilmazOrders = await orderService.GetAdminOrdersAsync(new AdminOrderQuery
        {
            Search = "Yılmaz",
            PageSize = 20
        });
        Assert.Equal(4, yilmazOrders.TotalCount);
    }

    [Fact]
    public async Task CreateOrder_GeneratesUniqueOrderNumbers()
    {
        var (db, conn, cartService, orderService) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Dealer dealer = await db.Dealers.FirstAsync();
        Product product = await db.Products.FirstAsync();

        await cartService.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = product.Id, Quantity = 1 });
        OrderDetailDto first = await orderService.CreateOrderFromCartAsync(dealer.Id, dealer.UserId, new CreateOrderRequest());

        await cartService.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = product.Id, Quantity = 1 });
        OrderDetailDto second = await orderService.CreateOrderFromCartAsync(dealer.Id, dealer.UserId, new CreateOrderRequest());

        Assert.NotEqual(first.OrderNumber, second.OrderNumber);
    }
}
