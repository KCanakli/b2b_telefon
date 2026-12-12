namespace B2B.API.Middleware;

/// <summary>
/// XSS, Clickjacking ve MIME-sniffing saldırılarına karşı zorunlu HTTP güvenlik başlıklarını ekler.
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        IHeaderDictionary headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        headers["Content-Security-Policy"] = "default-src 'self'; frame-ancestors 'none';";

        await next(context);
    }
}
