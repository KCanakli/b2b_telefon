namespace B2B.Application.Auth;

/// <summary>
/// Kimlik doğrulama ve oturum akışlarına özel durum sınıfı.
/// </summary>
public sealed class AuthException(int statusCode, string code, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}
