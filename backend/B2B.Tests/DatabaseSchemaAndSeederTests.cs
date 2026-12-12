using B2B.Domain.Constants;
using B2B.Domain.Entities;
using B2B.Domain.Enums;
using B2B.Infrastructure.Persistence;
using B2B.Infrastructure.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace B2B.Tests;

public class DatabaseSchemaAndSeederTests
{
    private static async Task<(B2BDbContext Db, SqliteConnection Conn)> CreateInMemoryDbAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();

        var options = new DbContextOptionsBuilder<B2BDbContext>()
            .UseSqlite(conn)
            .Options;

        var db = new B2BDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return (db, conn);
    }

    [Fact]
    public async Task Seeder_IsIdempotent_AndPopulatesExpectedMasterData()
    {
        var (db, conn) = await CreateInMemoryDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var hasher = new PasswordHashService();
        await DatabaseSeeder.SeedAsync(db, hasher);
        await DatabaseSeeder.SeedAsync(db, hasher); // İkinci çalıştırmada çoğalma olmamalı

        Assert.Equal(2, await db.Roles.CountAsync());
        Assert.Equal(8, await db.PhoneBrands.CountAsync());
        Assert.Equal(4, await db.ProductCategories.CountAsync());
        Assert.Equal(5, await db.CargoCompanies.CountAsync());
        Assert.Equal(3, await db.Users.CountAsync());
        Assert.Equal(2, await db.Dealers.CountAsync());
        Assert.Equal(24, await db.Products.CountAsync());
        Assert.True(await db.ProductPhoneBrands.CountAsync() >= 24);
    }

    [Fact]
    public async Task MultiCriteriaFilter_SamsungAndSarjSoketiAndUsbC_ReturnsMatchingProductsOnly()
    {
        var (db, conn) = await CreateInMemoryDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var hasher = new PasswordHashService();
        await DatabaseSeeder.SeedAsync(db, hasher);

        var results = await db.Products
            .Where(p => p.IsActive)
            .Where(p => p.ProductPhoneBrands.Any(pb => pb.PhoneBrand.Slug == "samsung"))
            .Where(p =>
                (p.Name.Contains("Şarj Soket") || (p.Description ?? "").Contains("Şarj Soket") || (p.Specifications ?? "").Contains("Şarj Soket")) &&
                (p.Name.Contains("USB-C") || (p.Description ?? "").Contains("USB-C") || (p.Specifications ?? "").Contains("USB-C")))
            .OrderBy(p => p.Code)
            .ToListAsync();

        Assert.Equal(2, results.Count);
        Assert.All(results, p => Assert.StartsWith("B2B-SARJ-", p.Code));
    }

    [Fact]
    public async Task OrderItemSnapshot_RemainsUnchanged_WhenProductUpdatedLater()
    {
        var (db, conn) = await CreateInMemoryDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var hasher = new PasswordHashService();
        await DatabaseSeeder.SeedAsync(db, hasher);

        var dealer = await db.Dealers.Include(d => d.User).FirstAsync();
        var product = await db.Products.FirstAsync();
        decimal originalPrice = product.Price;
        string originalName = product.Name;
        string originalCode = product.Code;

        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = "ORD-2026-0001",
            DealerId = dealer.Id,
            Status = OrderStatus.New,
            TotalAmount = originalPrice * 3,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        order.Items.Add(new OrderItem
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            ProductId = product.Id,
            ProductCodeSnapshot = originalCode,
            ProductNameSnapshot = originalName,
            UnitPriceSnapshot = originalPrice,
            Quantity = 3,
            LineTotal = originalPrice * 3
        });

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        // Ürün adı ve fiyatı sonradan güncelleniyor
        product.Name = "Güncellenmiş Yeni Ürün Adı";
        product.Price = originalPrice + 500m;
        await db.SaveChangesAsync();

        var savedItem = await db.OrderItems.AsNoTracking().FirstAsync(i => i.OrderId == order.Id);
        Assert.Equal(originalCode, savedItem.ProductCodeSnapshot);
        Assert.Equal(originalName, savedItem.ProductNameSnapshot);
        Assert.Equal(originalPrice, savedItem.UnitPriceSnapshot);
        Assert.Equal(originalPrice * 3, savedItem.LineTotal);
    }

    [Fact]
    public void PasswordHashService_UsesRandomSalt_AndVerifiesAccurately()
    {
        var hasher = new PasswordHashService();
        string hash1 = hasher.HashPassword("GucluSifre123!");
        string hash2 = hasher.HashPassword("GucluSifre123!");

        Assert.NotEqual(hash1, hash2);
        Assert.True(hasher.VerifyPassword("GucluSifre123!", hash1));
        Assert.True(hasher.VerifyPassword("GucluSifre123!", hash2));
        Assert.False(hasher.VerifyPassword("YanlisSifre!", hash1));
        Assert.True(ThemeNames.IsValid(ThemeNames.CorporateNavy));
        Assert.False(ThemeNames.IsValid("gecersiz-tema"));
    }
}
