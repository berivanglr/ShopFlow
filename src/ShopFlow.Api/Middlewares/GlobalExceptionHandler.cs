using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Api.Middlewares;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail, errorCode) = exception switch
        {
            DomainException domainEx => (
                StatusCodes.Status422UnprocessableEntity,
                "İş Kuralı İhlali",
                domainEx.Message,
                domainEx.Code),

            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Eşzamanlılık Çakışması",
                "İşlem yaptığınız veri başka bir kullanıcı tarafından güncellendi. Lütfen sayfayı yenileyip tekrar deneyin.",
                "CONCURRENCY_CONFLICT"),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Sunucu Hatası",
                environment.IsDevelopment()
                    ? exception.Message
                    : "Beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin.",
                "INTERNAL_SERVER_ERROR")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Beklenmeyen sunucu hatası: {TraceId}", httpContext.TraceIdentifier);
        }
        else
        {
            logger.LogWarning("İşlenen hata [{ErrorCode}]: {Message}", errorCode, detail);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path,
            Extensions =
            {
                ["errorCode"] = errorCode,
                ["traceId"] = httpContext.TraceIdentifier
            }
        };

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }
}