using Microsoft.Extensions.Caching.Memory;
using CariTakip.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CariTakip.WebApi.Services;

public class MemoryCacheService : ICacheService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<MemoryCacheService> _logger;
    private readonly HashSet<string> _cacheKeys = new();

    public MemoryCacheService(IMemoryCache cache, ILogger<MemoryCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public Task<T?> GetAsync<T>(string key) where T : class
    {
        try
        {
            var value = _cache.Get<T>(key);
            return Task.FromResult(value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Cache'den veri alınırken hata: {Key}", key);
            return Task.FromResult<T?>(null);
        }
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? expiry = null) where T : class
    {
        try
        {
            var options = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expiry ?? TimeSpan.FromMinutes(30),
                SlidingExpiration = TimeSpan.FromMinutes(5)
            };

            _cache.Set(key, value, options);
            _cacheKeys.Add(key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Cache'e veri kaydedilirken hata: {Key}", key);
        }

        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key)
    {
        try
        {
            _cache.Remove(key);
            _cacheKeys.Remove(key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Cache'den veri silinirken hata: {Key}", key);
        }

        return Task.CompletedTask;
    }

    public Task RemoveByPatternAsync(string pattern)
    {
        try
        {
            var keysToRemove = _cacheKeys.Where(k => k.Contains(pattern)).ToList();
            foreach (var key in keysToRemove)
            {
                _cache.Remove(key);
                _cacheKeys.Remove(key);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Pattern ile cache temizlenirken hata: {Pattern}", pattern);
        }

        return Task.CompletedTask;
    }
}
