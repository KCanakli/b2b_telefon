using B2B.Application.Auth;
using B2B.Application.Interfaces;
using B2B.Domain.Constants;
using B2B.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace B2B.Infrastructure.Services;

public sealed class AuthService(
    IB2BDbContext db,
    IPasswordHashService passwordHasher,
    IJwtTokenService jwtTokenService) : IAuthService
{
    private const int MaxFailedLoginAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public async Task<AuthTokenResult> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        string normalizedEmail = request.Email.Trim().ToLowerInvariant();

        User? user = await db.Users
            .Include(u => u.Role)
            .Include(u => u.Dealer)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, ct);

        if (user is null)
        {
            throw new AuthException(401, "INVALID_CREDENTIALS", "E-posta veya şifre hatalı.");
        }

        if (!IsAccountActive(user))
        {
            throw new AuthException(
                403,
                "ACCOUNT_INACTIVE",
                "Hesabınız pasif durumdadır. Yönetici ile iletişime geçin.");
        }

        DateTime now = DateTime.UtcNow;

        if (user.LockoutUntilUtc.HasValue && user.LockoutUntilUtc.Value > now)
        {
            int remainingMinutes = Math.Max(1, (int)Math.Ceiling((user.LockoutUntilUtc.Value - now).TotalMinutes));
            throw new AuthException(
                423,
                "ACCOUNT_LOCKED",
                $"Çok fazla hatalı giriş denemesi. Hesabınız {remainingMinutes} dakika boyunca kilitlendi.");
        }

        if (!passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= MaxFailedLoginAttempts)
            {
                user.LockoutUntilUtc = now.Add(LockoutDuration);
                await db.SaveChangesAsync(ct);

                throw new AuthException(
                    423,
                    "ACCOUNT_LOCKED",
                    "Çok fazla hatalı giriş denemesi. Hesabınız 15 dakika boyunca kilitlendi.");
            }

            await db.SaveChangesAsync(ct);
            throw new AuthException(401, "INVALID_CREDENTIALS", "E-posta veya şifre hatalı.");
        }

        user.FailedLoginCount = 0;
        user.LockoutUntilUtc = null;

        return await IssueTokensAndBuildResultAsync(user, now, ct);
    }

    public async Task<AuthTokenResult> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new AuthException(401, "INVALID_REFRESH_TOKEN", "Oturum yenileme belirteci geçersiz.");
        }

        string tokenHash = jwtTokenService.HashToken(refreshToken.Trim());

        RefreshToken? existing = await db.RefreshTokens
            .Include(r => r.User)
                .ThenInclude(u => u.Role)
            .Include(r => r.User)
                .ThenInclude(u => u.Dealer)
            .FirstOrDefaultAsync(r => r.TokenHash == tokenHash, ct);

        if (existing is null)
        {
            throw new AuthException(401, "INVALID_REFRESH_TOKEN", "Oturum yenileme belirteci geçersiz.");
        }

        DateTime now = DateTime.UtcNow;

        // İptal edilmiş bir yenileme token'ı tekrar kullanıldıysa çalınma şüphesiyle tüm aktif token'ları iptal et
        if (existing.RevokedAtUtc is not null)
        {
            List<RefreshToken> activeUserTokens = await db.RefreshTokens
                .Where(r => r.UserId == existing.UserId && r.RevokedAtUtc == null)
                .ToListAsync(ct);

            foreach (RefreshToken activeToken in activeUserTokens)
            {
                activeToken.RevokedAtUtc = now;
            }

            await db.SaveChangesAsync(ct);
            throw new AuthException(
                401,
                "REFRESH_TOKEN_REUSED",
                "Oturum güvenlik nedeniyle sonlandırıldı. Lütfen tekrar giriş yapın.");
        }

        if (existing.ExpiresAtUtc <= now || !IsAccountActive(existing.User))
        {
            existing.RevokedAtUtc = now;
            await db.SaveChangesAsync(ct);
            throw new AuthException(401, "REFRESH_TOKEN_EXPIRED", "Oturum süreniz dolmuştur. Lütfen tekrar giriş yapın.");
        }

        var (rawToken, newHash, refreshExpiresAtUtc) = jwtTokenService.GenerateRefreshToken();
        existing.RevokedAtUtc = now;
        existing.ReplacedByTokenHash = newHash;

        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = existing.UserId,
            TokenHash = newHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = refreshExpiresAtUtc
        });

        var (accessToken, accessExpiresAtUtc) = jwtTokenService.GenerateAccessToken(existing.User);
        await db.SaveChangesAsync(ct);

        var response = new AuthResponse(accessToken, accessExpiresAtUtc, MapUserDto(existing.User));
        return new AuthTokenResult(response, rawToken, refreshExpiresAtUtc);
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        string tokenHash = jwtTokenService.HashToken(refreshToken.Trim());
        RefreshToken? existing = await db.RefreshTokens
            .FirstOrDefaultAsync(r => r.TokenHash == tokenHash && r.RevokedAtUtc == null, ct);

        if (existing is not null)
        {
            existing.RevokedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<AuthUserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        User? user = await db.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .Include(u => u.Dealer)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null || !IsAccountActive(user))
        {
            throw new AuthException(401, "UNAUTHORIZED_USER", "Oturum geçersiz veya hesabınız pasif durumdadır.");
        }

        return MapUserDto(user);
    }

    public async Task<AuthUserDto> UpdatePreferredThemeAsync(Guid userId, string theme, CancellationToken ct = default)
    {
        if (!ThemeNames.IsValid(theme))
        {
            throw new InvalidOperationException("Geçersiz tema seçimi.");
        }

        User? user = await db.Users
            .Include(u => u.Role)
            .Include(u => u.Dealer)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null || !IsAccountActive(user))
        {
            throw new AuthException(401, "UNAUTHORIZED_USER", "Oturum geçersiz veya hesabınız pasif durumdadır.");
        }

        user.PreferredTheme = theme.Trim().ToLowerInvariant();
        await db.SaveChangesAsync(ct);

        return MapUserDto(user);
    }

    private async Task<AuthTokenResult> IssueTokensAndBuildResultAsync(
        User user,
        DateTime now,
        CancellationToken ct)
    {
        var (accessToken, accessExpiresAtUtc) = jwtTokenService.GenerateAccessToken(user);
        var (rawRefresh, refreshHash, refreshExpiresAtUtc) = jwtTokenService.GenerateRefreshToken();

        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = refreshHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = refreshExpiresAtUtc
        });

        await db.SaveChangesAsync(ct);

        var response = new AuthResponse(accessToken, accessExpiresAtUtc, MapUserDto(user));
        return new AuthTokenResult(response, rawRefresh, refreshExpiresAtUtc);
    }

    private static bool IsAccountActive(User user)
    {
        if (!user.IsActive)
        {
            return false;
        }

        if (string.Equals(user.Role.Name, RoleNames.Dealer, StringComparison.OrdinalIgnoreCase))
        {
            return user.Dealer is not null && user.Dealer.IsActive;
        }

        return true;
    }

    private static AuthUserDto MapUserDto(User user) =>
        new(
            user.Id,
            user.Email,
            user.FullName,
            user.Role.Name,
            user.Dealer?.Id,
            user.Dealer?.CompanyName,
            user.PreferredTheme);
}
