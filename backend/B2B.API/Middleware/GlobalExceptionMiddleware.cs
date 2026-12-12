using System.Net;
using System.Text.Json;
using B2B.Application.Auth;
using B2B.Application.Common;

namespace B2B.API.Middleware;

/// <summary>
/// Merkezi hata yönetimi: iç istisna detaylarını kullanıcıya sızdırmaz, TraceId ile yapılandırılmış hata döner.
/// </summary>
public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (AuthException ex)
        {
            logger.LogWarning("Kimlik doğrulama hatası ({Code}). TraceId: {TraceId}", ex.Code, context.TraceIdentifier);
            await WriteErrorAsync(context, (HttpStatusCode)ex.StatusCode, ex.Code, ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogWarning(ex, "Yetkisiz erişim engellendi. TraceId: {TraceId}", context.TraceIdentifier);
            await WriteErrorAsync(context, HttpStatusCode.Forbidden, "FORBIDDEN", "Bu işlem için yetkiniz bulunmuyor.");
        }
        catch (KeyNotFoundException ex)
        {
            logger.LogWarning(ex, "Kayıt bulunamadı. TraceId: {TraceId}", context.TraceIdentifier);
            await WriteErrorAsync(context, HttpStatusCode.NotFound, "NOT_FOUND", ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "İş kuralı ihlali. TraceId: {TraceId}", context.TraceIdentifier);
            await WriteErrorAsync(context, HttpStatusCode.BadRequest, "BUSINESS_RULE", ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Beklenmeyen sunucu hatası. TraceId: {TraceId}", context.TraceIdentifier);
            await WriteErrorAsync(
                context,
                HttpStatusCode.InternalServerError,
                "SERVER_ERROR",
                "İşlem sırasında beklenmeyen bir hata oluştu.");
        }
    }

    private static async Task WriteErrorAsync(
        HttpContext context,
        HttpStatusCode statusCode,
        string code,
        string message)
    {
        if (context.Response.HasStarted) return;

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        var payload = new ApiErrorResponse
        {
            Code = code,
            Message = message,
            TraceId = context.TraceIdentifier
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOpts));
    }
}
