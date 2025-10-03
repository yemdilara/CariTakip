using CariTakip.WebApi.Services;
using System.Diagnostics;
using System.Text.Json;

namespace CariTakip.WebApi.Middleware;

public class AuditMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IServiceProvider _serviceProvider;

    public AuditMiddleware(RequestDelegate next, IServiceProvider serviceProvider)
    {
        _next = next;
        _serviceProvider = serviceProvider;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (ShouldAudit(context))
        {
            using var scope = _serviceProvider.CreateScope();
            var auditService = scope.ServiceProvider.GetRequiredService<IAuditService>();

            var originalBodyStream = context.Response.Body;
            using var responseBodyStream = new MemoryStream();
            context.Response.Body = responseBodyStream;

            var startTime = DateTime.UtcNow;

            await _next(context);

            var endTime = DateTime.UtcNow;
            var responseTime = (endTime - startTime).TotalMilliseconds;

            await LogAuditTrail(context, auditService, startTime, responseTime);

            await responseBodyStream.CopyToAsync(originalBodyStream);
        }
        else
        {
            await _next(context);
        }
    }

    private static bool ShouldAudit(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLower();
        var method = context.Request.Method.ToUpper();

        // Sadece veri değiştiren işlemleri audit et
        return (method == "POST" || method == "PUT" || method == "DELETE") &&
               !string.IsNullOrEmpty(path) &&
               !path.Contains("health") &&
               !path.Contains("swagger");
    }

    private static async Task LogAuditTrail(HttpContext context, IAuditService auditService,
        DateTime startTime, double responseTime)
    {
        try
        {
            var userId = context.User?.Identity?.Name ?? "Anonim";
            var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "Bilinmeyen";
            var userAgent = context.Request.Headers.UserAgent.ToString();

            await auditService.LogAsync(new AuditLog
            {
                UserId = userId,
                Action = $"{context.Request.Method} {context.Request.Path}",
                IpAddress = ipAddress,
                UserAgent = userAgent,
                Timestamp = startTime,
                ResponseTime = responseTime,
                StatusCode = context.Response.StatusCode,
                Details = GetRequestDetails(context)
            });
        }
        catch (Exception ex)
        {
            // Audit hatası uygulamayı durdurmamalı
            var logger = context.RequestServices.GetRequiredService<ILogger<AuditMiddleware>>();
            logger.LogError(ex, "Audit log kaydedilirken hata oluştu");
        }
    }

    private static string GetRequestDetails(HttpContext context)
    {
        var details = new
        {
            Path = context.Request.Path.Value,
            Method = context.Request.Method,
            QueryString = context.Request.QueryString.Value,
            ContentType = context.Request.ContentType,
            ContentLength = context.Request.ContentLength
        };

        return JsonSerializer.Serialize(details);
    }
}