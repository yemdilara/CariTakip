using System.Security.Claims;
using System.Text.RegularExpressions;
using CariTakip.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CariTakip.WebApi.Services;

public class SecurityService : ISecurityService
{
    private readonly ICacheService _cache;
    private readonly ILogger<SecurityService> _logger;

    private static readonly HashSet<string> DangerousPatterns = new()
    {
        "'", "--", "/*", "*/", "xp_", "sp_", "union", "select", "insert",
        "update", "delete", "drop", "create", "alter", "exec", "execute"
    };

    private static readonly HashSet<string> AllowedExtensions = new()
    {
        ".jpg", ".jpeg", ".png", ".gif", ".pdf", ".doc", ".docx", ".xls", ".xlsx"
    };

    public SecurityService(ICacheService cache, ILogger<SecurityService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public bool IsValidInput(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return true;

        var lowerInput = input.ToLowerInvariant();
        return !DangerousPatterns.Any(pattern => lowerInput.Contains(pattern));
    }

    public string SanitizeInput(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return input;

        // Temel temizlik
        var sanitized = input.Trim();

        // HTML encode
        sanitized = System.Web.HttpUtility.HtmlEncode(sanitized);

        return sanitized;
    }

    public bool IsAllowedFileType(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return false;

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return AllowedExtensions.Contains(extension);
    }

    public bool IsValidGuid(string input)
    {
        return Guid.TryParse(input, out _);
    }

    public async Task<bool> CheckRateLimitAsync(string key, int maxRequests, TimeSpan window)
    {
        try
        {
            var requests = await _cache.GetAsync<List<DateTime>>($"rate_limit_{key}") ?? new List<DateTime>();

            var cutoff = DateTime.UtcNow.Subtract(window);
            requests = requests.Where(r => r > cutoff).ToList();

            if (requests.Count >= maxRequests)
            {
                _logger.LogWarning("Rate limit aşıldı: {Key}, {Count}/{Max}", key, requests.Count, maxRequests);
                return false;
            }

            requests.Add(DateTime.UtcNow);
            await _cache.SetAsync($"rate_limit_{key}", requests, window);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Rate limit kontrolü sırasında hata: {Key}", key);
            return true; // Hata durumunda geçmesine izin ver
        }
    }
}