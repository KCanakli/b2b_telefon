using System.ComponentModel.DataAnnotations;

namespace B2B.Application.Auth;

public sealed class LoginRequest
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [MaxLength(180, ErrorMessage = "E-posta en fazla 180 karakter olabilir.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [MinLength(6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [MaxLength(128, ErrorMessage = "Şifre en fazla 128 karakter olabilir.")]
    public string Password { get; set; } = string.Empty;
}

public sealed record AuthUserDto(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    Guid? DealerId,
    string? CompanyName,
    string PreferredTheme);

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    AuthUserDto User);

public sealed class UpdateThemeRequest
{
    [Required(ErrorMessage = "Tema adı zorunludur.")]
    [MaxLength(40, ErrorMessage = "Tema adı en fazla 40 karakter olabilir.")]
    public string Theme { get; set; } = string.Empty;
}

public sealed record AuthTokenResult(
    AuthResponse Response,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc);
