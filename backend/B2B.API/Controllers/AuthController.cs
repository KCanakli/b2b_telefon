using B2B.Application.Auth;
using B2B.Application.Common;
using B2B.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace B2B.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IAuthService authService,
    ICurrentUserService currentUser) : ControllerBase
{
    public const string RefreshCookieName = "b2b_refresh_token";

    [AllowAnonymous]
    [EnableRateLimiting("AuthLimiter")]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken ct)
    {
        AuthTokenResult result = await authService.LoginAsync(request, ct);
        SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresAtUtc);
        return Ok(result.Response);
    }

    [AllowAnonymous]
    [EnableRateLimiting("AuthLimiter")]
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken ct)
    {
        if (!HasCsrfHeader())
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse
            {
                Code = "CSRF_HEADER_REQUIRED",
                Message = "Güvenlik doğrulama başlığı eksik.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        string? refreshToken = Request.Cookies[RefreshCookieName];
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return Unauthorized(new ApiErrorResponse
            {
                Code = "REFRESH_TOKEN_MISSING",
                Message = "Oturum yenileme bilgisi bulunamadı.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        AuthTokenResult result = await authService.RefreshAsync(refreshToken, ct);
        SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresAtUtc);
        return Ok(result.Response);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        if (!HasCsrfHeader())
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse
            {
                Code = "CSRF_HEADER_REQUIRED",
                Message = "Güvenlik doğrulama başlığı eksik.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        string? refreshToken = Request.Cookies[RefreshCookieName];
        await authService.LogoutAsync(refreshToken, ct);
        ClearRefreshCookie();
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<AuthUserDto>> Me(CancellationToken ct)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Unauthorized();
        }

        AuthUserDto user = await authService.GetCurrentUserAsync(currentUser.UserId.Value, ct);
        return Ok(user);
    }

    [Authorize]
    [HttpPatch("theme")]
    public async Task<ActionResult<AuthUserDto>> UpdateTheme(
        [FromBody] UpdateThemeRequest request,
        CancellationToken ct)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Unauthorized();
        }

        AuthUserDto updated = await authService.UpdatePreferredThemeAsync(currentUser.UserId.Value, request.Theme, ct);
        return Ok(updated);
    }

    private bool HasCsrfHeader() =>
        string.Equals(Request.Headers["X-Requested-With"].ToString(), "XMLHttpRequest", StringComparison.Ordinal);

    private CookieOptions BuildRefreshCookieOptions(DateTime? expiresUtc = null) =>
        new()
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth",
            Secure = Request.IsHttps,
            Expires = expiresUtc
        };

    private void SetRefreshCookie(string token, DateTime expiresAtUtc)
    {
        Response.Cookies.Append(RefreshCookieName, token, BuildRefreshCookieOptions(expiresAtUtc));
    }

    private void ClearRefreshCookie()
    {
        Response.Cookies.Delete(RefreshCookieName, BuildRefreshCookieOptions());
    }
}
