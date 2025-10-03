using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Filters;
using CariTakip.WebApi.Services;

namespace CariTakip.WebApi.Middleware;

// Security Middleware
public class SecurityMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<SecurityMiddleware> _logger;
    private static readonly HashSet<string> DangerousPatterns = new()
    {
        "'", "\"", "--", "/*", "*/", "xp_", "sp_", "union", "select", "insert", "update", "delete",
        "drop", "create", "alter", "exec", "execute", "<script", "javascript:", "vbscript:", "onload=",
        "onerror=", "onclick=", "../", "..\\", "%2e%2e", "%2f", "%5c"
    };

    public SecurityMiddleware(RequestDelegate next, ILogger<SecurityMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // SQL Injection ve XSS kontrolü
        if (ContainsDangerousContent(context.Request))
        {
            _logger.LogWarning("Şüpheli içerik tespit edildi. IP: {IP}, Path: {Path}",
                context.Connection.RemoteIpAddress, context.Request.Path);

            context.Response.StatusCode = 400;
            await context.Response.WriteAsync("Geçersiz içerik tespit edildi.");
            return;
        }

        // Request size kontrolü (DOS saldırı koruması)
        if (context.Request.ContentLength > 10 * 1024 * 1024) // 10MB limit
        {
            _logger.LogWarning("Çok büyük request tespit edildi. IP: {IP}, Size: {Size}",
                context.Connection.RemoteIpAddress, context.Request.ContentLength);

            context.Response.StatusCode = 413;
            await context.Response.WriteAsync("Request boyutu çok büyük.");
            return;
        }

        await _next(context);
    }

    private static bool ContainsDangerousContent(HttpRequest request)
    {
        // Query string kontrolü
        foreach (var param in request.Query)
        {
            if (ContainsDangerousPattern(param.Value.ToString()))
                return true;
        }

        // Route values kontrolü
        foreach (var value in request.RouteValues.Values)
        {
            if (value != null && ContainsDangerousPattern(value.ToString()))
                return true;
        }

        return false;
    }

    private static bool ContainsDangerousPattern(string? input)
    {
        if (string.IsNullOrEmpty(input)) return false;

        var lowerInput = input.ToLowerInvariant();
        return DangerousPatterns.Any(pattern => lowerInput.Contains(pattern));
    }
}