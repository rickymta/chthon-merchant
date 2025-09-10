using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Application.Behaviors;

/// <summary>
/// MediatR Pipeline Behavior for caching query results
/// Only applies to queries that implement ICacheableQuery
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class CachingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<CachingBehavior<TRequest, TResponse>> _logger;

    public CachingBehavior(IDistributedCache cache, ILogger<CachingBehavior<TRequest, TResponse>> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        // Only cache queries that implement ICacheableQuery
        if (request is not ICacheableQuery cacheableQuery)
        {
            return await next();
        }

        var cacheKey = cacheableQuery.CacheKey;
        
        _logger.LogDebug("Checking cache for key: {CacheKey}", cacheKey);

        // Try to get from cache
        var cachedResponse = await _cache.GetStringAsync(cacheKey, cancellationToken);
        
        if (!string.IsNullOrEmpty(cachedResponse))
        {
            _logger.LogDebug("Cache hit for key: {CacheKey}", cacheKey);
            
            try
            {
                var deserializedResponse = JsonSerializer.Deserialize<TResponse>(cachedResponse);
                if (deserializedResponse != null)
                {
                    return deserializedResponse;
                }
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Failed to deserialize cached response for key: {CacheKey}", cacheKey);
            }
        }

        _logger.LogDebug("Cache miss for key: {CacheKey}", cacheKey);

        // Execute the request
        var response = await next();

        // Cache the response if it's not null
        if (response != null)
        {
            try
            {
                var serializedResponse = JsonSerializer.Serialize(response);
                var options = new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = cacheableQuery.CacheDuration
                };

                await _cache.SetStringAsync(cacheKey, serializedResponse, options, cancellationToken);
                
                _logger.LogDebug("Cached response for key: {CacheKey} with duration: {Duration}", 
                    cacheKey, cacheableQuery.CacheDuration);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to cache response for key: {CacheKey}", cacheKey);
            }
        }

        return response;
    }
}

/// <summary>
/// Interface for queries that can be cached
/// </summary>
public interface ICacheableQuery
{
    /// <summary>
    /// Unique cache key for this query
    /// </summary>
    string CacheKey { get; }

    /// <summary>
    /// How long to cache the result
    /// </summary>
    TimeSpan CacheDuration { get; }
}

/// <summary>
/// MediatR Pipeline Behavior for invalidating cache based on commands
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class CacheInvalidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<CacheInvalidationBehavior<TRequest, TResponse>> _logger;

    public CacheInvalidationBehavior(IDistributedCache cache, ILogger<CacheInvalidationBehavior<TRequest, TResponse>> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var response = await next();

        // Only invalidate cache for commands that implement ICacheInvalidator
        if (request is ICacheInvalidator cacheInvalidator)
        {
            var cacheKeysToInvalidate = cacheInvalidator.GetCacheKeysToInvalidate();
            
            if (cacheKeysToInvalidate?.Any() == true)
            {
                var invalidationTasks = cacheKeysToInvalidate.Select(key => InvalidateCacheKey(key, cancellationToken));
                await Task.WhenAll(invalidationTasks);
                
                _logger.LogDebug("Invalidated cache keys: {CacheKeys}", string.Join(", ", cacheKeysToInvalidate));
            }
        }

        return response;
    }

    private async Task InvalidateCacheKey(string cacheKey, CancellationToken cancellationToken)
    {
        try
        {
            await _cache.RemoveAsync(cacheKey, cancellationToken);
            _logger.LogDebug("Successfully invalidated cache key: {CacheKey}", cacheKey);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to invalidate cache key: {CacheKey}", cacheKey);
        }
    }
}

/// <summary>
/// Interface for commands that should invalidate specific cache keys
/// </summary>
public interface ICacheInvalidator
{
    /// <summary>
    /// Gets the cache keys that should be invalidated when this command is executed
    /// </summary>
    /// <returns>Collection of cache keys to invalidate</returns>
    IEnumerable<string> GetCacheKeysToInvalidate();
}

/// <summary>
/// Helper class for generating consistent cache keys
/// </summary>
public static class CacheKeyHelper
{
    private const string KeySeparator = ":";
    
    /// <summary>
    /// Generates a cache key for merchant-related queries
    /// </summary>
    /// <param name="merchantId">Merchant ID</param>
    /// <param name="queryType">Type of query</param>
    /// <param name="additionalKeys">Additional key components</param>
    /// <returns>Generated cache key</returns>
    public static string GenerateMerchantKey(string merchantId, string queryType, params string[] additionalKeys)
    {
        var keyParts = new List<string> { "merchant", merchantId, queryType };
        keyParts.AddRange(additionalKeys);
        return string.Join(KeySeparator, keyParts);
    }

    /// <summary>
    /// Generates a cache key for order-related queries
    /// </summary>
    /// <param name="orderId">Order ID</param>
    /// <param name="queryType">Type of query</param>
    /// <param name="additionalKeys">Additional key components</param>
    /// <returns>Generated cache key</returns>
    public static string GenerateOrderKey(string orderId, string queryType, params string[] additionalKeys)
    {
        var keyParts = new List<string> { "order", orderId, queryType };
        keyParts.AddRange(additionalKeys);
        return string.Join(KeySeparator, keyParts);
    }

    /// <summary>
    /// Generates a cache key for payment-related queries
    /// </summary>
    /// <param name="paymentId">Payment ID</param>
    /// <param name="queryType">Type of query</param>
    /// <param name="additionalKeys">Additional key components</param>
    /// <returns>Generated cache key</returns>
    public static string GeneratePaymentKey(string paymentId, string queryType, params string[] additionalKeys)
    {
        var keyParts = new List<string> { "payment", paymentId, queryType };
        keyParts.AddRange(additionalKeys);
        return string.Join(KeySeparator, keyParts);
    }

    /// <summary>
    /// Generates a cache key for analytics queries
    /// </summary>
    /// <param name="entityType">Entity type (merchant, order, payment, etc.)</param>
    /// <param name="entityId">Entity ID</param>
    /// <param name="dateRange">Date range identifier</param>
    /// <param name="additionalKeys">Additional key components</param>
    /// <returns>Generated cache key</returns>
    public static string GenerateAnalyticsKey(string entityType, string entityId, string dateRange, params string[] additionalKeys)
    {
        var keyParts = new List<string> { "analytics", entityType, entityId, dateRange };
        keyParts.AddRange(additionalKeys);
        return string.Join(KeySeparator, keyParts);
    }

    /// <summary>
    /// Generates wildcard patterns for cache invalidation
    /// </summary>
    /// <param name="prefix">Key prefix</param>
    /// <param name="entityId">Entity ID</param>
    /// <returns>Wildcard pattern</returns>
    public static string GenerateWildcardPattern(string prefix, string entityId)
    {
        return $"{prefix}{KeySeparator}{entityId}{KeySeparator}*";
    }
}
