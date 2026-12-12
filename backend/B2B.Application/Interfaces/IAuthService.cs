using B2B.Application.Auth;

namespace B2B.Application.Interfaces;

public interface IAuthService
{
    Task<AuthTokenResult> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<AuthTokenResult> RefreshAsync(string refreshToken, CancellationToken ct = default);
    Task LogoutAsync(string? refreshToken, CancellationToken ct = default);
    Task<AuthUserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
    Task<AuthUserDto> UpdatePreferredThemeAsync(Guid userId, string theme, CancellationToken ct = default);
}
