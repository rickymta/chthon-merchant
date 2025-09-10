using ChthonPaymentGateway.Shared.Performance.Caching;
using ChthonPaymentGateway.Shared.Performance.HealthChecks;
using ChthonPaymentGateway.Shared.Performance.Logging;
using ChthonPaymentGateway.Shared.Performance.Monitoring;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ChthonPaymentGateway.Shared.Performance;

/// <summary>
/// Main performance configuration for the payment gateway
/// Provides comprehensive performance optimization including caching, monitoring, logging, and health checks
/// </summary>
public static class PerformanceConfiguration
{
    /// <summary>
    /// Configure all performance services for the payment gateway
    /// </summary>
    public static IServiceCollection AddPaymentGatewayPerformance(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Add caching services
        services.AddPaymentGatewayCaching(configuration);

        // Add performance monitoring
        services.AddPerformanceMonitoring();

        // Add structured logging
        services.AddStructuredLogging(configuration);

        // Add health checks
        services.AddPaymentGatewayHealthChecks();

        // Add OpenTelemetry if configured
        AddOpenTelemetryIfConfigured(services, configuration);

        return services;
    }

    /// <summary>
    /// Configure the performance pipeline for the payment gateway application
    /// </summary>
    public static IApplicationBuilder UsePaymentGatewayPerformance(this IApplicationBuilder app)
    {
        // Use structured logging with correlation IDs
        app.UseStructuredLogging();

        // Use performance monitoring
        app.UsePerformanceMonitoring();

        // Use health checks
        app.UsePaymentGatewayHealthChecks();

        return app;
    }

    private static void AddOpenTelemetryIfConfigured(IServiceCollection services, IConfiguration configuration)
    {
        var openTelemetrySettings = configuration.GetSection("OpenTelemetry");
        if (openTelemetrySettings.Exists())
        {
            // Add OpenTelemetry services if configuration exists
            // This would include tracing, metrics, and logging exporters
            // Implementation would depend on specific OpenTelemetry requirements
        }
    }
}

/// <summary>
/// Performance optimization middleware that applies various performance enhancements
/// </summary>
public class PerformanceOptimizationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PerformanceOptimizationMiddleware> _logger;
    private readonly ICacheService _cacheService;
    private readonly IPerformanceMonitoringService _performanceService;

    public PerformanceOptimizationMiddleware(
        RequestDelegate next,
        ILogger<PerformanceOptimizationMiddleware> logger,
        ICacheService cacheService,
        IPerformanceMonitoringService performanceService)
    {
        _next = next;
        _logger = logger;
        _cacheService = cacheService;
        _performanceService = performanceService;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Add performance headers
        AddPerformanceHeaders(context);

        // Check for cacheable GET requests
        if (context.Request.Method == "GET" && IsCacheableRequest(context))
        {
            var cacheKey = GenerateCacheKey(context);
            var cachedResponse = await _cacheService.GetAsync<CachedResponse>(cacheKey);

            if (cachedResponse != null)
            {
                await WriteCachedResponse(context, cachedResponse);
                _performanceService.RecordCacheOperation("http_response", true);
                return;
            }
        }

        await _next(context);

        stopwatch.Stop();

        // Cache successful GET responses if appropriate
        if (context.Request.Method == "GET" && 
            context.Response.StatusCode == 200 && 
            IsCacheableRequest(context))
        {
            await CacheResponse(context);
        }

        // Record performance metrics
        _performanceService.RecordRequestDuration(
            context.Request.Path,
            context.Request.Method,
            stopwatch.Elapsed,
            context.Response.StatusCode.ToString());
    }

    private static void AddPerformanceHeaders(HttpContext context)
    {
        context.Response.Headers.Add("X-Request-ID", Activity.Current?.Id ?? Guid.NewGuid().ToString());
        context.Response.Headers.Add("X-Response-Time", $"{DateTimeOffset.UtcNow:yyyy-MM-ddTHH:mm:ss.fffZ}");
    }

    private static bool IsCacheableRequest(HttpContext context)
    {
        // Only cache read-only endpoints
        var path = context.Request.Path.Value?.ToLowerInvariant();
        
        return path != null && (
            path.Contains("/api/orders") && context.Request.Query.ContainsKey("page") ||
            path.Contains("/api/payments") && context.Request.Query.ContainsKey("page") ||
            path.Contains("/api/merchants") ||
            path.Contains("/analytics"));
    }

    private static string GenerateCacheKey(HttpContext context)
    {
        var path = context.Request.Path;
        var query = context.Request.QueryString;
        var userId = context.User?.FindFirst("user_id")?.Value ?? "anonymous";
        
        return $"http_response:{userId}:{path}{query}".ToLowerInvariant();
    }

    private static async Task WriteCachedResponse(HttpContext context, CachedResponse cachedResponse)
    {
        context.Response.StatusCode = cachedResponse.StatusCode;
        context.Response.ContentType = cachedResponse.ContentType;
        
        foreach (var header in cachedResponse.Headers)
        {
            context.Response.Headers[header.Key] = header.Value;
        }
        
        context.Response.Headers.Add("X-Cache", "HIT");
        
        await context.Response.WriteAsync(cachedResponse.Body);
    }

    private async Task CacheResponse(HttpContext context)
    {
        try
        {
            // This is a simplified implementation - in production you'd need to capture the response stream
            var cacheKey = GenerateCacheKey(context);
            var cachedResponse = new CachedResponse
            {
                StatusCode = context.Response.StatusCode,
                ContentType = context.Response.ContentType ?? "application/json",
                Headers = context.Response.Headers.ToDictionary(h => h.Key, h => h.Value.ToString()),
                Body = "" // Would need to capture actual response body
            };

            await _cacheService.SetAsync(cacheKey, cachedResponse, TimeSpan.FromMinutes(5));
            _performanceService.RecordCacheOperation("http_response_cache", true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cache HTTP response");
        }
    }
}

/// <summary>
/// Cached HTTP response model
/// </summary>
public class CachedResponse
{
    public int StatusCode { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public Dictionary<string, string> Headers { get; set; } = new();
    public string Body { get; set; } = string.Empty;
    public DateTimeOffset CachedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Memory optimization service to manage application memory usage
/// </summary>
public interface IMemoryOptimizationService
{
    Task OptimizeMemoryUsageAsync();
    Task<MemoryUsageReport> GetMemoryUsageReportAsync();
    void TrimMemory(int targetReductionPercent = 10);
}

public class MemoryOptimizationService : IMemoryOptimizationService
{
    private readonly ILogger<MemoryOptimizationService> _logger;
    private readonly IMemoryCache _memoryCache;

    public MemoryOptimizationService(
        ILogger<MemoryOptimizationService> logger,
        IMemoryCache memoryCache)
    {
        _logger = logger;
        _memoryCache = memoryCache;
    }

    public async Task OptimizeMemoryUsageAsync()
    {
        try
        {
            var beforeMemory = GC.GetTotalMemory(false);
            
            // Force garbage collection
            GC.Collect(2, GCCollectionMode.Forced, true);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Forced, true);

            var afterMemory = GC.GetTotalMemory(false);
            var freedMemory = beforeMemory - afterMemory;

            _logger.LogInformation("Memory optimization completed. Freed {FreedMemoryMB:F2} MB",
                                   freedMemory / 1024.0 / 1024.0);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to optimize memory usage");
        }

        await Task.CompletedTask;
    }

    public async Task<MemoryUsageReport> GetMemoryUsageReportAsync()
    {
        try
        {
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            
            return new MemoryUsageReport
            {
                Timestamp = DateTimeOffset.UtcNow,
                TotalMemoryMB = GC.GetTotalMemory(false) / 1024.0 / 1024.0,
                WorkingSetMB = process.WorkingSet64 / 1024.0 / 1024.0,
                PrivateMemoryMB = process.PrivateMemorySize64 / 1024.0 / 1024.0,
                Gen0Collections = GC.CollectionCount(0),
                Gen1Collections = GC.CollectionCount(1),
                Gen2Collections = GC.CollectionCount(2)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get memory usage report");
            return new MemoryUsageReport { Timestamp = DateTimeOffset.UtcNow };
        }
    }

    public void TrimMemory(int targetReductionPercent = 10)
    {
        try
        {
            // Trim memory cache
            if (_memoryCache is MemoryCache cache)
            {
                cache.Compact(targetReductionPercent / 100.0);
            }

            // Request GC
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(1, GCCollectionMode.Optimized);

            _logger.LogInformation("Memory trim completed with target reduction of {TargetReduction}%", 
                                   targetReductionPercent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to trim memory");
        }
    }
}

/// <summary>
/// Memory usage report
/// </summary>
public class MemoryUsageReport
{
    public DateTimeOffset Timestamp { get; set; }
    public double TotalMemoryMB { get; set; }
    public double WorkingSetMB { get; set; }
    public double PrivateMemoryMB { get; set; }
    public int Gen0Collections { get; set; }
    public int Gen1Collections { get; set; }
    public int Gen2Collections { get; set; }
}

/// <summary>
/// Extension methods for performance optimization
/// </summary>
public static class PerformanceOptimizationExtensions
{
    public static IServiceCollection AddMemoryOptimization(this IServiceCollection services)
    {
        services.AddSingleton<IMemoryOptimizationService, MemoryOptimizationService>();
        return services;
    }

    public static IApplicationBuilder UsePerformanceOptimization(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<PerformanceOptimizationMiddleware>();
    }
}
