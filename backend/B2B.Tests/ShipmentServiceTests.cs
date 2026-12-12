using B2B.Application.Common;
using B2B.Application.Orders;
using B2B.Application.Shipments;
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

public class ShipmentServiceTests
{
    private static async Task<(B2BDbContext Db, SqliteConnection Conn, ShipmentService Service)> CreateContextAsync()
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

        var templateProvider = new TemplateCargoTrackingProvider();
        var resolver = new CargoTrackingProviderResolver([templateProvider]);
        var orderService = new OrderService(db, templateProvider);
        var shipmentService = new ShipmentService(db, resolver, orderService);

        return (db, conn, shipmentService);
    }

    [Fact]
    public async Task UpsertShipment_CreatesShipment_AutoMarksOrderShipped_AndLogsHistory()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        User admin = await db.Users.Include(u => u.Role).FirstAsync(u => u.Role.Name == RoleNames.Admin);
        Order approvedOrder = await db.Orders.FirstAsync(o => o.Status == OrderStatus.Approved);
        CargoCompany cargo = await db.CargoCompanies.FirstAsync(c => c.ProviderCode == "YURTICI");

        OrderDetailDto detail = await service.UpsertOrderShipmentAsync(
            approvedOrder.Id,
            admin.Id,
            new UpsertShipmentRequest
            {
                CargoCompanyId = cargo.Id,
                TrackingNumber = "YK-TEST-123456",
                Description = "Kuryeye teslim edildi",
                MarkOrderAsShipped = true
            });

        Assert.Equal((int)OrderStatus.Shipped, detail.StatusCode);
        Assert.NotNull(detail.Shipment);
        Assert.Equal("YK-TEST-123456", detail.Shipment!.TrackingNumber);
        Assert.Contains("YK-TEST-123456", detail.Shipment.TrackingUrl);
        Assert.StartsWith("https://", detail.Shipment.TrackingUrl);
        Assert.Equal(2, detail.StatusHistory.Count);
        Assert.Contains("YK-TEST-123456", detail.StatusHistory[0].Note);
    }

    [Fact]
    public async Task UpsertShipment_UpdatesExistingShipment_AndRejectsCancelledOrder()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        User admin = await db.Users.Include(u => u.Role).FirstAsync(u => u.Role.Name == RoleNames.Admin);
        Order shippedOrder = await db.Orders.Include(o => o.Shipment).FirstAsync(o => o.Status == OrderStatus.Shipped);
        CargoCompany aras = await db.CargoCompanies.FirstAsync(c => c.ProviderCode == "ARAS");

        OrderDetailDto updated = await service.UpsertOrderShipmentAsync(
            shippedOrder.Id,
            admin.Id,
            new UpsertShipmentRequest
            {
                CargoCompanyId = aras.Id,
                TrackingNumber = "AR-UPDATED-999",
                Description = "Şube aktarımda",
                MarkOrderAsShipped = true
            });

        Assert.Equal(aras.Id, updated.Shipment!.CargoCompanyId);
        Assert.Equal("AR-UPDATED-999", updated.Shipment.TrackingNumber);

        Order cancelledOrder = await db.Orders.FirstAsync(o => o.Status == OrderStatus.Cancelled);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UpsertOrderShipmentAsync(
                cancelledOrder.Id,
                admin.Id,
                new UpsertShipmentRequest
                {
                    CargoCompanyId = aras.Id,
                    TrackingNumber = "NO-ALLOW-123"
                }));
    }

    [Fact]
    public async Task CargoCompanyCrud_EnforcesHttpsTemplate_AndTogglesStatus()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateCargoCompanyAsync(new SaveCargoCompanyRequest
            {
                Name = "Sahte Kargo",
                ProviderCode = "FAKE",
                TrackingUrlTemplate = "javascript:alert(1)?code={trackingNumber}"
            }));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateCargoCompanyAsync(new SaveCargoCompanyRequest
            {
                Name = "Eksik Şablon",
                ProviderCode = "MISSING",
                TrackingUrlTemplate = "https://kargo.example.com/takip"
            }));

        CargoCompanyDto created = await service.CreateCargoCompanyAsync(new SaveCargoCompanyRequest
        {
            Name = "HepsiJET Kurumsal",
            ProviderCode = "hepsijet",
            TrackingUrlTemplate = "https://www.hepsijet.com/takip?no={trackingNumber}",
            IsActive = true
        });

        Assert.Equal("HEPSIJET", created.ProviderCode);
        Assert.True(created.IsActive);

        CargoCompanyDto deactivated = await service.SetCargoCompanyStatusAsync(created.Id, false);
        Assert.False(deactivated.IsActive);

        IReadOnlyList<CargoCompanyDto> activeOnly = await service.GetCargoCompaniesAsync(onlyActive: true);
        Assert.DoesNotContain(activeOnly, c => c.Id == created.Id);
    }

    [Fact]
    public async Task GetShipments_FiltersByCargoCompanyAndSearch()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        PagedResult<AdminShipmentListItemDto> all = await service.GetAdminShipmentsAsync(new AdminShipmentQuery());
        Assert.Equal(3, all.TotalCount);

        CargoCompany yurtici = await db.CargoCompanies.FirstAsync(c => c.ProviderCode == "YURTICI");
        PagedResult<AdminShipmentListItemDto> yurticiOnly = await service.GetAdminShipmentsAsync(new AdminShipmentQuery
        {
            CargoCompanyId = yurtici.Id
        });

        Assert.Equal(2, yurticiOnly.TotalCount);
        Assert.All(yurticiOnly.Items, s => Assert.Equal(yurtici.Id, s.CargoCompanyId));

        PagedResult<AdminShipmentListItemDto> searched = await service.GetAdminShipmentsAsync(new AdminShipmentQuery
        {
            Search = "AR552910384"
        });
        Assert.Single(searched.Items);
        Assert.Equal("ORD-DEMO-1002", searched.Items[0].OrderNumber);
    }

    [Fact]
    public async Task DeleteShipment_RemovesShipmentCleanly()
    {
        var (db, conn, service) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        Order shippedOrder = await db.Orders.Include(o => o.Shipment).FirstAsync(o => o.Shipment != null);
        OrderDetailDto afterDelete = await service.DeleteOrderShipmentAsync(shippedOrder.Id);

        Assert.Null(afterDelete.Shipment);
    }
}
