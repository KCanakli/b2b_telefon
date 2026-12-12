using B2B.Application.Carts;
using B2B.Domain.Entities;
using B2B.Infrastructure.Persistence;
using B2B.Infrastructure.Security;
using B2B.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace B2B.Tests;

public class DealerCartServiceTests
{
    private static async Task<(B2BDbContext Db, SqliteConnection Conn, DealerCartService Service)> CreateContextAsync()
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

        return (db, conn, new DealerCartService(db));
    }

    [Fact]
    public async Task AddAndIncrementItem_PersistsCartAndCalculatesServerTotals()
    {
        var (db, conn, cart) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Dealer dealer = await db.Dealers.FirstAsync();
        List<Product> products = await db.Products.OrderBy(p => p.Code).Take(2).ToListAsync();

        await cart.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = products[0].Id, Quantity = 2 });
        await cart.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = products[0].Id, Quantity = 3 });
        CartDto updated = await cart.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = products[1].Id, Quantity = 1 });

        Assert.Equal(2, updated.DistinctProductCount);
        Assert.Equal(6, updated.TotalItemCount);

        decimal expectedTotal = (products[0].Price * 5) + (products[1].Price * 1);
        Assert.Equal(expectedTotal, updated.TotalAmount);
        Assert.False(updated.HasUnavailableItems);
    }

    [Fact]
    public async Task UpdateAndRemoveItem_RecalculatesTotalsAndHandlesZeroQuantity()
    {
        var (db, conn, cart) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Dealer dealer = await db.Dealers.FirstAsync();
        List<Product> products = await db.Products.OrderBy(p => p.Code).Take(2).ToListAsync();

        await cart.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = products[0].Id, Quantity = 2 });
        await cart.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = products[1].Id, Quantity = 4 });

        CartDto afterUpdate = await cart.UpdateItemQuantityAsync(dealer.Id, products[0].Id, 5);
        Assert.Equal(9, afterUpdate.TotalItemCount);
        Assert.Equal((products[0].Price * 5) + (products[1].Price * 4), afterUpdate.TotalAmount);

        // 0 adet girildiğinde kalem silinmeli
        CartDto afterZero = await cart.UpdateItemQuantityAsync(dealer.Id, products[1].Id, 0);
        Assert.Equal(1, afterZero.DistinctProductCount);
        Assert.Equal(5, afterZero.TotalItemCount);
        Assert.Equal(products[0].Price * 5, afterZero.TotalAmount);

        CartDto afterRemove = await cart.RemoveItemAsync(dealer.Id, products[0].Id);
        Assert.Equal(0, afterRemove.TotalItemCount);
        Assert.Equal(0m, afterRemove.TotalAmount);
    }

    [Fact]
    public async Task ClearCart_IsolatesBetweenDealers()
    {
        var (db, conn, cart) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        List<Dealer> dealers = await db.Dealers.OrderBy(d => d.CompanyName).ToListAsync();
        Product p = await db.Products.FirstAsync();

        await cart.AddItemAsync(dealers[0].Id, new AddCartItemRequest { ProductId = p.Id, Quantity = 3 });
        await cart.AddItemAsync(dealers[1].Id, new AddCartItemRequest { ProductId = p.Id, Quantity = 7 });

        CartDto cleared0 = await cart.ClearCartAsync(dealers[0].Id);
        Assert.Equal(0, cleared0.TotalItemCount);

        CartDto dealer1Cart = await cart.GetCartAsync(dealers[1].Id);
        Assert.Equal(7, dealer1Cart.TotalItemCount);
        Assert.Equal(p.Price * 7, dealer1Cart.TotalAmount);
    }

    [Fact]
    public async Task AddInactiveProduct_Rejected_AndDeactivatedCartItemFlagged()
    {
        var (db, conn, cart) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Dealer dealer = await db.Dealers.FirstAsync();
        List<Product> products = await db.Products.Take(2).ToListAsync();

        products[0].IsActive = false;
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cart.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = products[0].Id, Quantity = 1 }));

        await cart.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = products[1].Id, Quantity = 2 });

        // Ürün sepete eklendikten sonra admin tarafından pasife alınırsa sepet uyarısı dönmeli
        products[1].IsActive = false;
        await db.SaveChangesAsync();

        CartDto current = await cart.GetCartAsync(dealer.Id);
        Assert.True(current.HasUnavailableItems);
        Assert.False(current.Items[0].IsProductActive);
    }

    [Fact]
    public async Task QuantityBounds_AreEnforced()
    {
        var (db, conn, cart) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Dealer dealer = await db.Dealers.FirstAsync();
        Product p = await db.Products.FirstAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cart.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = p.Id, Quantity = 0 }));

        await cart.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = p.Id, Quantity = 9990 });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cart.AddItemAsync(dealer.Id, new AddCartItemRequest { ProductId = p.Id, Quantity = 15 }));
    }
}
