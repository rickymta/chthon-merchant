using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;

namespace ChthonPaymentGateway.Shared.Performance.Caching;

/// <summary>
/// Multi-level caching service providing both in-memory and distributed caching
/// Implements cache-aside pattern with automatic fallback and performance optimization
/// </summary>
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default) where T : class;
    Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiry = null, CancellationToken cancellationToken = default) where T : class;
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
    Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);
    Task<IDictionary<string, T?>> GetManyAsync<T>(IEnumerable<string> keys, CancellationToken cancellationToken = default) where T : class;
    Task SetManyAsync<T>(IDictionary<string, T> items, TimeSpan? expiry = null, CancellationToken cancellationToken = default) where T : class;
}

public class MultiLevelCacheService : ICacheService
{
    private readonly IMemoryCache _memoryCache;
    private readonly IDistributedCache _distributedCache;
    private readonly CacheSettings _settings;
    private readonly ILogger<MultiLevelCacheService> _logger;

    public MultiLevelCacheService(
        IMemoryCache memoryCache,
        IDistributedCache distributedCache,
        CacheSettings settings,
        ILogger<MultiLevelCacheService> logger)
    {
        _memoryCache = memoryCache;
        _distributedCache = distributedCache;
        _settings = settings;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        var fullKey = GetFullKey(key);
        
        try
        {
            // Try L1 cache (memory) first
            if (_memoryCache.TryGetValue(fullKey, out var memoryValue) && memoryValue is T memoryResult)
            {
                _logger.LogDebug("Cache hit (L1) for key {Key}", key);
                return memoryResult;
            }

            // Try L2 cache (distributed)
            var distributedValue = await _distributedCache.GetStringAsync(fullKey, cancellationToken);
            if (!string.IsNullOrEmpty(distributedValue))
            {
                var result = JsonSerializer.Deserialize<T>(distributedValue);
                if (result != null)
                {
                    // Store in L1 cache for faster access
                    var memoryOptions = new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = _settings.L1CacheExpiry,
                        Priority = CacheItemPriority.Normal
                    };
                    _memoryCache.Set(fullKey, result, memoryOptions);
                    
                    _logger.LogDebug("Cache hit (L2) for key {Key}, promoted to L1", key);
                    return result;
                }
            }

            _logger.LogDebug("Cache miss for key {Key}", key);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get cache value for key {Key}", key);
            return null;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default) where T : class
    {
        var fullKey = GetFullKey(key);
        var actualExpiry = expiry ?? _settings.DefaultExpiry;

        try
        {
            // Set in L1 cache (memory)
            var memoryOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMilliseconds(Math.Min(actualExpiry.TotalMilliseconds, _settings.L1CacheExpiry.TotalMilliseconds)),
                Priority = CacheItemPriority.Normal
            };
            _memoryCache.Set(fullKey, value, memoryOptions);

            // Set in L2 cache (distributed)
            var json = JsonSerializer.Serialize(value);
            var distributedOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = actualExpiry
            };
            await _distributedCache.SetStringAsync(fullKey, json, distributedOptions, cancellationToken);

            _logger.LogDebug("Cache set for key {Key} with expiry {Expiry}", key, actualExpiry);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to set cache value for key {Key}", key);
        }
    }

    public async Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiry = null, CancellationToken cancellationToken = default) where T : class
    {
        var cachedValue = await GetAsync<T>(key, cancellationToken);
        if (cachedValue != null)
        {
            return cachedValue;
        }

        try
        {
            var value = await factory();
            if (value != null)
            {
                await SetAsync(key, value, expiry, cancellationToken);
            }
            return value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to execute factory function for cache key {Key}", key);
            throw;
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        var fullKey = GetFullKey(key);

        try
        {
            _memoryCache.Remove(fullKey);
            await _distributedCache.RemoveAsync(fullKey, cancellationToken);
            
            _logger.LogDebug("Cache removed for key {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to remove cache value for key {Key}", key);
        }
    }

    public async Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default)
    {
        try
        {
            // For memory cache, we need to track keys manually or use a different approach
            // This is a simplified implementation - in production, consider using a more sophisticated pattern matching
            _logger.LogWarning("Pattern-based cache removal not fully implemented for memory cache. Pattern: {Pattern}", pattern);

            // For distributed cache, this would require a Redis-specific implementation
            // or storing keys in a separate collection for pattern matching
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to remove cache values by pattern {Pattern}", pattern);
        }
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        var fullKey = GetFullKey(key);

        try
        {
            if (_memoryCache.TryGetValue(fullKey, out _))
            {
                return true;
            }

            var distributedValue = await _distributedCache.GetStringAsync(fullKey, cancellationToken);
            return !string.IsNullOrEmpty(distributedValue);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to check cache existence for key {Key}", key);
            return false;
        }
    }

    public async Task<IDictionary<string, T?>> GetManyAsync<T>(IEnumerable<string> keys, CancellationToken cancellationToken = default) where T : class
    {
        var results = new Dictionary<string, T?>();
        var fullKeys = keys.Select(k => new { Original = k, Full = GetFullKey(k) }).ToList();

        try
        {
            // Check L1 cache first
            var remainingKeys = new List<(string Original, string Full)>();
            
            foreach (var keyPair in fullKeys)
            {
                if (_memoryCache.TryGetValue(keyPair.Full, out var memoryValue) && memoryValue is T memoryResult)
                {
                    results[keyPair.Original] = memoryResult;
                }
                else
                {
                    remainingKeys.Add((keyPair.Original, keyPair.Full));
                }
            }

            // Check L2 cache for remaining keys
            var distributedTasks = remainingKeys.Select(async keyPair =>
            {
                var distributedValue = await _distributedCache.GetStringAsync(keyPair.Full, cancellationToken);
                if (!string.IsNullOrEmpty(distributedValue))
                {
                    var result = JsonSerializer.Deserialize<T>(distributedValue);
                    if (result != null)
                    {
                        // Promote to L1 cache
                        var memoryOptions = new MemoryCacheEntryOptions
                        {
                            AbsoluteExpirationRelativeToNow = _settings.L1CacheExpiry,
                            Priority = CacheItemPriority.Normal
                        };
                        _memoryCache.Set(keyPair.Full, result, memoryOptions);
                        return (keyPair.Original, result);
                    }
                }
                return (keyPair.Original, default(T));
            });

            var distributedResults = await Task.WhenAll(distributedTasks);
            foreach (var (original, result) in distributedResults)
            {
                results[original] = result;
            }

            return results;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get multiple cache values");
            return results;
        }
    }

    public async Task SetManyAsync<T>(IDictionary<string, T> items, TimeSpan? expiry = null, CancellationToken cancellationToken = default) where T : class
    {
        var actualExpiry = expiry ?? _settings.DefaultExpiry;

        try
        {
            var tasks = items.Select(async kvp =>
            {
                await SetAsync(kvp.Key, kvp.Value, actualExpiry, cancellationToken);
            });

            await Task.WhenAll(tasks);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to set multiple cache values");
        }
    }

    private string GetFullKey(string key)
    {
        return $"{_settings.KeyPrefix}:{key}";
    }
}

/// <summary>
/// Specialized caching service for specific domain entities
/// Provides optimized caching strategies for different data types
/// </summary>
public interface IDomainCacheService
{
    Task<TEntity?> GetEntityAsync<TEntity>(string entityId, CancellationToken cancellationToken = default) where TEntity : class;
    Task SetEntityAsync<TEntity>(string entityId, TEntity entity, CancellationToken cancellationToken = default) where TEntity : class;
    Task InvalidateEntityAsync<TEntity>(string entityId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TEntity>> GetEntitiesAsync<TEntity>(IEnumerable<string> entityIds, CancellationToken cancellationToken = default) where TEntity : class;
    Task InvalidateEntitiesByPattern<TEntity>(string pattern, CancellationToken cancellationToken = default);
}

public class DomainCacheService : IDomainCacheService
{
    private readonly ICacheService _cacheService;
    private readonly CacheSettings _settings;
    private readonly ILogger<DomainCacheService> _logger;

    public DomainCacheService(
        ICacheService cacheService,
        CacheSettings settings,
        ILogger<DomainCacheService> logger)
    {
        _cacheService = cacheService;
        _settings = settings;
        _logger = logger;
    }

    public async Task<TEntity?> GetEntityAsync<TEntity>(string entityId, CancellationToken cancellationToken = default) where TEntity : class
    {
        var cacheKey = GetEntityCacheKey<TEntity>(entityId);
        return await _cacheService.GetAsync<TEntity>(cacheKey, cancellationToken);
    }

    public async Task SetEntityAsync<TEntity>(string entityId, TEntity entity, CancellationToken cancellationToken = default) where TEntity : class
    {
        var cacheKey = GetEntityCacheKey<TEntity>(entityId);
        var expiry = GetEntityExpiry<TEntity>();
        await _cacheService.SetAsync(cacheKey, entity, expiry, cancellationToken);
    }

    public async Task InvalidateEntityAsync<TEntity>(string entityId, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetEntityCacheKey<TEntity>(entityId);
        await _cacheService.RemoveAsync(cacheKey, cancellationToken);
        
        _logger.LogDebug("Invalidated cache for entity {EntityType}:{EntityId}", typeof(TEntity).Name, entityId);
    }

    public async Task<IEnumerable<TEntity>> GetEntitiesAsync<TEntity>(IEnumerable<string> entityIds, CancellationToken cancellationToken = default) where TEntity : class
    {
        var cacheKeys = entityIds.ToDictionary(id => GetEntityCacheKey<TEntity>(id), id => id);
        var results = await _cacheService.GetManyAsync<TEntity>(cacheKeys.Keys, cancellationToken);
        
        return results.Values.Where(v => v != null).Cast<TEntity>();
    }

    public async Task InvalidateEntitiesByPattern<TEntity>(string pattern, CancellationToken cancellationToken = default)
    {
        var fullPattern = GetEntityCacheKey<TEntity>(pattern);
        await _cacheService.RemoveByPatternAsync(fullPattern, cancellationToken);
        
        _logger.LogDebug("Invalidated cache for entity pattern {EntityType}:{Pattern}", typeof(TEntity).Name, pattern);
    }

    private string GetEntityCacheKey<TEntity>(string entityId)
    {
        return $"entity:{typeof(TEntity).Name.ToLowerInvariant()}:{entityId}";
    }

    private TimeSpan GetEntityExpiry<TEntity>()
    {
        var entityType = typeof(TEntity).Name;
        
        // Different expiry times based on entity type
        return entityType switch
        {
            "Order" => TimeSpan.FromMinutes(15), // Orders change frequently
            "Payment" => TimeSpan.FromMinutes(30), // Payments are relatively stable
            "Merchant" => TimeSpan.FromHours(2), // Merchant info changes rarely
            "ApiKey" => TimeSpan.FromMinutes(5), // API keys need fresh permission checks
            "User" => TimeSpan.FromMinutes(30), // User info is moderately stable
            _ => _settings.DefaultExpiry
        };
    }
}

/// <summary>
/// Cache configuration settings
/// </summary>
public class CacheSettings
{
    public const string SectionName = "CacheSettings";

    public string KeyPrefix { get; set; } = "chthon_pg";
    public TimeSpan DefaultExpiry { get; set; } = TimeSpan.FromMinutes(30);
    public TimeSpan L1CacheExpiry { get; set; } = TimeSpan.FromMinutes(5);
    public bool EnableCompression { get; set; } = true;
    public int MaxMemoryCacheSizeMB { get; set; } = 100;
}

/// <summary>
/// Extension methods for cache service registration
/// </summary>
public static class CacheServiceExtensions
{
    public static IServiceCollection AddPaymentGatewayCaching(this IServiceCollection services, IConfiguration configuration)
    {
        var cacheSettings = configuration.GetSection(CacheSettings.SectionName).Get<CacheSettings>() ?? new CacheSettings();
        services.AddSingleton(cacheSettings);

        // Configure memory cache
        services.AddMemoryCache(options =>
        {
            options.SizeLimit = cacheSettings.MaxMemoryCacheSizeMB * 1024 * 1024; // Convert MB to bytes
        });

        // Configure distributed cache (Redis)
        var connectionString = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrEmpty(connectionString))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = connectionString;
                options.InstanceName = "ChthonPaymentGateway";
            });
        }
        else
        {
            // Fallback to in-memory distributed cache for development
            services.AddDistributedMemoryCache();
        }

        services.AddScoped<ICacheService, MultiLevelCacheService>();
        services.AddScoped<IDomainCacheService, DomainCacheService>();

        return services;
    }
}
