using System.IdentityModel.Tokens.Jwt;
using B2B.Application.Auth;
using B2B.Domain.Constants;
using B2B.Domain.Entities;
using B2B.Infrastructure.Persistence;
using B2B.Infrastructure.Security;
using B2B.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace B2B.Tests;

public class AuthServiceTests
{
    private static async Task<(B2BDbContext Db, SqliteConnection Conn, AuthService Service)> CreateAuthContextAsync()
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
        var authService = new AuthService(db, hasher, jwtService);
        return (db, conn, authService);
    }

    [Fact]
    public async Task AdminLogin_ValidCredentials_ReturnsJwtWithoutDealerIdAndHashesRefreshToken()
    {
        var (db, conn, auth) = await CreateAuthContextAsync();
        await using var _ = conn;
        await using var __ = db;

        AuthTokenResult result = await auth.LoginAsync(new LoginRequest
        {
            Email = "admin@b2btelefon.com",
            Password = "Admin123!"
        });

        Assert.Equal(RoleNames.Admin, result.Response.User.Role);
        Assert.Null(result.Response.User.DealerId);
        Assert.False(string.IsNullOrWhiteSpace(result.Response.AccessToken));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Response.AccessToken);
        Assert.Equal(RoleNames.Admin, jwt.Claims.First(c => c.Type == "role").Value);
        Assert.DoesNotContain(jwt.Claims, c => c.Type == "dealer_id");

        RefreshToken? storedToken = await db.RefreshTokens.SingleOrDefaultAsync();
        Assert.NotNull(storedToken);
        Assert.NotEqual(result.RefreshToken, storedToken.TokenHash);
        Assert.Null(storedToken.RevokedAtUtc);
    }

    [Fact]
    public async Task DealerLogin_ValidCredentials_ReturnsDealerClaimsAndCompanyName()
    {
        var (db, conn, auth) = await CreateAuthContextAsync();
        await using var _ = conn;
        await using var __ = db;

        AuthTokenResult result = await auth.LoginAsync(new LoginRequest
        {
            Email = "BAYI1@B2BTELEFON.COM",
            Password = "Bayi123!"
        });

        Assert.Equal(RoleNames.Dealer, result.Response.User.Role);
        Assert.NotNull(result.Response.User.DealerId);
        Assert.False(string.IsNullOrWhiteSpace(result.Response.User.CompanyName));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Response.AccessToken);
        Assert.Equal(RoleNames.Dealer, jwt.Claims.First(c => c.Type == "role").Value);
        Assert.Equal(result.Response.User.DealerId!.Value.ToString(), jwt.Claims.First(c => c.Type == "dealer_id").Value);
    }

    [Fact]
    public async Task Login_LocksAccountAfterFiveFailures_AndBlocksValidPasswordDuringLockout()
    {
        var (db, conn, auth) = await CreateAuthContextAsync();
        await using var _ = conn;
        await using var __ = db;

        for (int i = 1; i <= 4; i++)
        {
            var ex = await Assert.ThrowsAsync<AuthException>(() =>
                auth.LoginAsync(new LoginRequest { Email = "bayi1@b2btelefon.com", Password = "WrongPassword!" }));
            Assert.Equal(401, ex.StatusCode);
        }

        // 5. hatalı deneme kilidi tetiklemeli
        var lockEx = await Assert.ThrowsAsync<AuthException>(() =>
            auth.LoginAsync(new LoginRequest { Email = "bayi1@b2btelefon.com", Password = "WrongPassword!" }));
        Assert.Equal(423, lockEx.StatusCode);
        Assert.Equal("ACCOUNT_LOCKED", lockEx.Code);

        // Kilit süresindeyken doğru şifre bile engellenmeli
        var stillLockedEx = await Assert.ThrowsAsync<AuthException>(() =>
            auth.LoginAsync(new LoginRequest { Email = "bayi1@b2btelefon.com", Password = "Bayi123!" }));
        Assert.Equal(423, stillLockedEx.StatusCode);
    }

    [Fact]
    public async Task RefreshToken_RotatesToken_AndRevokesAllTokensOnReuseDetection()
    {
        var (db, conn, auth) = await CreateAuthContextAsync();
        await using var _ = conn;
        await using var __ = db;

        AuthTokenResult login = await auth.LoginAsync(new LoginRequest
        {
            Email = "bayi1@b2btelefon.com",
            Password = "Bayi123!"
        });

        AuthTokenResult rotated = await auth.RefreshAsync(login.RefreshToken);
        Assert.NotEqual(login.RefreshToken, rotated.RefreshToken);

        // Eski token'ı tekrar kullanma (çalınma/tekrar kullanım senaryosu)
        var reuseEx = await Assert.ThrowsAsync<AuthException>(() => auth.RefreshAsync(login.RefreshToken));
        Assert.Equal(401, reuseEx.StatusCode);
        Assert.Equal("REFRESH_TOKEN_REUSED", reuseEx.Code);

        // Tüm aktif token'lar iptal edilmiş olmalı, bu yüzden yeni rotated token da artık geçersiz sayılmalı
        var secondUseEx = await Assert.ThrowsAsync<AuthException>(() => auth.RefreshAsync(rotated.RefreshToken));
        Assert.Equal(401, secondUseEx.StatusCode);
    }

    [Fact]
    public async Task Login_RejectsInactiveUserAndInactiveDealerWith403()
    {
        var (db, conn, auth) = await CreateAuthContextAsync();
        await using var _ = conn;
        await using var __ = db;

        User admin = await db.Users.Include(u => u.Role).FirstAsync(u => u.Email == "admin@b2btelefon.com");
        admin.IsActive = false;

        Dealer dealer2 = await db.Dealers.Include(d => d.User).FirstAsync(d => d.User.Email == "bayi2@b2btelefon.com");
        dealer2.IsActive = false;
        await db.SaveChangesAsync();

        var adminEx = await Assert.ThrowsAsync<AuthException>(() =>
            auth.LoginAsync(new LoginRequest { Email = "admin@b2btelefon.com", Password = "Admin123!" }));
        Assert.Equal(403, adminEx.StatusCode);

        var dealerEx = await Assert.ThrowsAsync<AuthException>(() =>
            auth.LoginAsync(new LoginRequest { Email = "bayi2@b2btelefon.com", Password = "Bayi123!" }));
        Assert.Equal(403, dealerEx.StatusCode);
    }

    [Fact]
    public async Task UpdatePreferredTheme_PersistsValidTheme_AndRejectsInvalidTheme()
    {
        var (db, conn, auth) = await CreateAuthContextAsync();
        await using var _ = conn;
        await using var __ = db;

        User admin = await db.Users.FirstAsync(u => u.Email == "admin@b2btelefon.com");

        AuthUserDto updated = await auth.UpdatePreferredThemeAsync(admin.Id, ThemeNames.DarkExecutive);
        Assert.Equal(ThemeNames.DarkExecutive, updated.PreferredTheme);

        AuthUserDto fetched = await auth.GetCurrentUserAsync(admin.Id);
        Assert.Equal(ThemeNames.DarkExecutive, fetched.PreferredTheme);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            auth.UpdatePreferredThemeAsync(admin.Id, "nonexistent-theme"));
    }
}
