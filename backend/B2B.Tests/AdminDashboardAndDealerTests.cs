using B2B.Application.Admin;
using B2B.Application.Auth;
using B2B.Domain.Constants;
using B2B.Infrastructure.Persistence;
using B2B.Infrastructure.Security;
using B2B.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace B2B.Tests;

public class AdminDashboardAndDealerTests
{
    private static async Task<(
        B2BDbContext Db,
        SqliteConnection Conn,
        AdminDashboardService Dashboard,
        AdminDealerService Dealers,
        AuthService Auth)> CreateContextAsync()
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

        var jwtOpts = Options.Create(new JwtOptions
        {
            SecretKey = "TestSecretKey_AtLeast32BytesLong_ForUnitTests!",
            Issuer = "B2B.Telefon.Test",
            Audience = "B2B.Telefon.TestWeb",
            AccessTokenMinutes = 15,
            RefreshTokenDays = 7
        });

        var jwtService = new JwtTokenService(jwtOpts);
        return (
            db,
            conn,
            new AdminDashboardService(db),
            new AdminDealerService(db, hasher),
            new AuthService(db, hasher, jwtService));
    }

    [Fact]
    public async Task Dashboard_ReturnsAccurateKpis_SevenStatuses_AndFourteenDayTrend()
    {
        var (db, conn, dashboardService, _, _) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        AdminDashboardDto dto = await dashboardService.GetDashboardAsync();

        Assert.Equal(24, dto.TotalProducts);
        Assert.Equal(24, dto.ActiveProducts);
        Assert.Equal(2, dto.TotalDealers);
        Assert.Equal(2, dto.ActiveDealers);

        Assert.Equal(7, dto.StatusDistribution.Count);
        Assert.Equal(1, dto.NewOrders);
        Assert.Equal(1, dto.PendingApprovalOrders);
        Assert.Equal(1, dto.ApprovedOrders);
        Assert.Equal(1, dto.PreparingOrders);
        Assert.Equal(1, dto.ShippedOrders);
        Assert.Equal(2, dto.CompletedOrders);
        Assert.Equal(1, dto.CancelledOrders);

        Assert.Equal(14, dto.DailySalesTrend.Count);
        Assert.Equal(8, dto.RecentOrders.Count);
        Assert.True(dto.TotalOrderAmount > dto.CompletedOrderAmount);

        for (int i = 1; i < dto.RecentOrders.Count; i++)
        {
            Assert.True(dto.RecentOrders[i - 1].CreatedAt >= dto.RecentOrders[i].CreatedAt);
        }
    }

    [Fact]
    public async Task CreateDealer_CreatesUserAndDealer_AllowsLogin_AndRejectsDuplicateEmail()
    {
        var (db, conn, _, dealerService, authService) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        AdminDealerDto created = await dealerService.CreateDealerAsync(new CreateDealerRequest
        {
            Email = "YeniBayi@Test.com",
            Password = "GucluBayiPassword1!",
            FullName = "Ayşe Kaya",
            CompanyName = "Kaya Mobil Toptan A.Ş.",
            TaxNumber = "5556667778",
            TaxOffice = "Beşiktaş",
            Phone = "0212 444 55 66",
            City = "İstanbul",
            Address = "Barbaros Bulvarı No:12"
        });

        Assert.Equal("yenibayi@test.com", created.Email);
        Assert.Equal("Kaya Mobil Toptan A.Ş.", created.CompanyName);
        Assert.True(created.IsActive);

        AuthTokenResult login = await authService.LoginAsync(new LoginRequest
        {
            Email = "yenibayi@test.com",
            Password = "GucluBayiPassword1!"
        });
        Assert.Equal(RoleNames.Dealer, login.Response.User.Role);
        Assert.Equal(created.Id, login.Response.User.DealerId);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            dealerService.CreateDealerAsync(new CreateDealerRequest
            {
                Email = "yenibayi@test.com",
                Password = "AnotherPassword1!",
                FullName = "Başka Kişi",
                CompanyName = "Başka Firma"
            }));
    }

    [Fact]
    public async Task UpdateDealer_UpdatesCompanyAndContactFields()
    {
        var (db, conn, _, dealerService, _) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        IReadOnlyList<AdminDealerDto> list = await dealerService.GetDealersAsync(null, null);
        AdminDealerDto target = list.First();

        AdminDealerDto updated = await dealerService.UpdateDealerAsync(target.Id, new UpdateDealerRequest
        {
            FullName = "Ahmet Yılmaz Güncel",
            CompanyName = "Yılmaz Teknoloji Ltd. Şti.",
            TaxNumber = "1112223334",
            TaxOffice = "Üsküdar",
            Phone = "0216 999 88 77",
            City = "İzmir",
            Address = "Alsancak Cad. No:5"
        });

        Assert.Equal("Ahmet Yılmaz Güncel", updated.FullName);
        Assert.Equal("Yılmaz Teknoloji Ltd. Şti.", updated.CompanyName);
        Assert.Equal("İzmir", updated.City);
        Assert.Equal("1112223334", updated.TaxNumber);
    }

    [Fact]
    public async Task SetDealerStatus_DeactivationRevokesRefreshTokens_AndBlocksLogin()
    {
        var (db, conn, _, dealerService, authService) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        AuthTokenResult login = await authService.LoginAsync(new LoginRequest
        {
            Email = "bayi1@b2btelefon.com",
            Password = "Bayi123!"
        });

        Guid dealerId = login.Response.User.DealerId!.Value;
        AdminDealerDto deactivated = await dealerService.SetDealerStatusAsync(dealerId, false);
        Assert.False(deactivated.IsActive);

        var refreshEx = await Assert.ThrowsAsync<AuthException>(() =>
            authService.RefreshAsync(login.RefreshToken));
        Assert.Equal(401, refreshEx.StatusCode);

        var loginEx = await Assert.ThrowsAsync<AuthException>(() =>
            authService.LoginAsync(new LoginRequest
            {
                Email = "bayi1@b2btelefon.com",
                Password = "Bayi123!"
            }));
        Assert.Equal(403, loginEx.StatusCode);
    }

    [Fact]
    public async Task GetDealers_FiltersBySearchAndActiveFlag()
    {
        var (db, conn, _, dealerService, _) = await CreateContextAsync();
        await using var _ = conn;
        await using var __ = db;

        IReadOnlyList<AdminDealerDto> all = await dealerService.GetDealersAsync(null, null);
        Assert.Equal(2, all.Count);

        AdminDealerDto ankaraDealer = all.First(d => d.City == "Ankara");
        await dealerService.SetDealerStatusAsync(ankaraDealer.Id, false);

        IReadOnlyList<AdminDealerDto> onlyActive = await dealerService.GetDealersAsync(null, true);
        Assert.Single(onlyActive);

        IReadOnlyList<AdminDealerDto> onlyInactive = await dealerService.GetDealersAsync("Ankara", false);
        Assert.Single(onlyInactive);
        Assert.Equal(ankaraDealer.Id, onlyInactive[0].Id);
    }
}
