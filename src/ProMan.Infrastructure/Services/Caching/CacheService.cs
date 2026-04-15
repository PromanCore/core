using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Settings;

namespace ProMan.Infrastructure.Services.Caching;

public class CacheService : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly CacheSettings _cacheSettings;
    private readonly IMemoryCache? _memoryCache;
    private readonly IDistributedCache? _distributedCache;

    public CacheService(IServiceProvider serviceProvider, IOptions<CacheSettings> cacheSettings)
    {
        _cacheSettings = cacheSettings.Value;
        _memoryCache = serviceProvider.GetService<IMemoryCache>();
        _distributedCache = serviceProvider.GetService<IDistributedCache>();
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        if (UseDistributedCache())
        {
            var cachedBytes = await _distributedCache!.GetAsync(key);
            if (cachedBytes is null || cachedBytes.Length == 0)
                return default;

            return JsonSerializer.Deserialize<T>(cachedBytes, JsonOptions);
        }

        if (_memoryCache is null || !_memoryCache.TryGetValue(key, out var cachedValue))
            return default;

        return cachedValue is T typedValue ? typedValue : default;
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan ttl)
    {
        if (UseDistributedCache())
        {
            var cachedBytes = JsonSerializer.SerializeToUtf8Bytes(value, JsonOptions);
            await _distributedCache!.SetAsync(
                key,
                cachedBytes,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = ttl
                });
            return;
        }

        _memoryCache?.Set(key, value, ttl);
    }

    public async Task RemoveAsync(string key)
    {
        if (UseDistributedCache())
        {
            await _distributedCache!.RemoveAsync(key);
            return;
        }

        _memoryCache?.Remove(key);
    }

    private bool UseDistributedCache()
    {
        return string.Equals(_cacheSettings.Provider, "Redis", StringComparison.OrdinalIgnoreCase)
               && _distributedCache is not null;
    }
}
