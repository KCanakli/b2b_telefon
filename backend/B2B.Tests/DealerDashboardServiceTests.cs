using B2B.Application.Dealers;
using B2B.Domain.Entities;
using B2B.Infrastructure.Cargo;
using B2B.Infrastructure.Persistence;
using B2B.Infrastructure.Security;
using B2B.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace B2B.Tests;

public class DealerDashboardServiceTests
{
    private static async Task<(B2BDbContext Db, SqliteConnection Conn, DealerDashboardService Service)> CreateContextAsync()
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

        return (db, conn, new DealerDashboardService(db, new TemplateCargoTrackingProvider()));
    }

    [Fact]
    public async Task GetDashboard_IsolatesOrdersStrictlyPerDealer()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Dealer d1 = await db.Dealers.Include(d => d.User).FirstAsync(d => d.User.Email == "bayi1@b2btelefon.com");
        Dealer d2 = await db.Dealers.Include(d => d.User).FirstAsync(d => d.User.Email == "bayi2@b2btelefon.com");

        DealerDashboardDto dash1 = await service.GetDashboardAsync(d1.Id);
        DealerDashboardDto dash2 = await service.GetDashboardAsync(d2.Id);

        Assert.Equal(d1.CompanyName, dash1.CompanyName);
        Assert.Equal(d2.CompanyName, dash2.CompanyName);
        Assert.Equal(4, dash1.TotalOrders);
        Assert.Equal(4, dash2.TotalOrders);

        HashSet<string> d1Orders = dash1.RecentOrders.Select(o => o.OrderNumber).ToHashSet();
        HashSet<string> d2Orders = dash2.RecentOrders.Select(o => o.OrderNumber).ToHashSet();
        Assert.Empty(d1Orders.Intersect(d2Orders));
    }

    [Fact]
    public async Task GetDashboard_ComputesKpisAndBuildsCargoTrackingUrls()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Dealer d1 = await db.Dealers.Include(d => d.User).FirstAsync(d => d.User.Email == "bayi1@b2btelefon.com");
        DealerDashboardDto dash1 = await service.GetDashboardAsync(d1.Id);

        // bayi1 demo siparişleri: 1 Completed, 1 Shipped, 1 Approved (PendingOrders), 1 New (PendingOrders)
        Assert.Equal(2, dash1.PendingOrders);
        Assert.Equal(0, dash1.PreparingOrders);
        Assert.Equal(1, dash1.ShippedOrders);
        Assert.Equal(1, dash1.CompletedOrders);
        Assert.Equal(0, dash1.CancelledOrders);
        Assert.Equal(3, dash1.OpenOrdersCount);
        Assert.True(dash1.TotalOrderAmount > 0m);

        var shippedOrder = dash1.RecentOrders.FirstOrDefault(o => !string.IsNullOrEmpty(o.TrackingNumber));
        Assert.NotNull(shippedOrder);
        Assert.StartsWith("https://", shippedOrder!.TrackingUrl);
        Assert.Contains(shippedOrder.TrackingNumber!, shippedOrder.TrackingUrl);
    }

    [Fact]
    public async Task GetDashboard_ThrowsUnauthorized_WhenDealerInactiveOrMissing()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Dealer d1 = await db.Dealers.FirstAsync();
        d1.IsActive = false;
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetDashboardAsync(d1.Id));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetDashboardAsync(Guid.NewGuid()));
    }
}
