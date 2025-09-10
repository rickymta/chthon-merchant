using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace ChthonPaymentGateway.Shared.Performance.Monitoring;

/// <summary>
/// Application performance monitoring service
/// Tracks metrics, performance counters, and system health indicators
/// </summary>
public interface IPerformanceMonitoringService
{
    void RecordRequestDuration(string endpoint, string method, TimeSpan duration, string statusCode);
    void RecordDatabaseOperation(string operation, TimeSpan duration, bool success);
    void RecordCacheOperation(string operation, bool hit);
    void RecordPaymentProcessing(TimeSpan duration, bool success, string paymentMethod);
    void RecordApiKeyUsage(string merchantId);
    void IncrementCounter(string counterName, TagList? tags = null);
    void RecordHistogram(string histogramName, double value, TagList? tags = null);
    void SetGauge(string gaugeName, double value, TagList? tags = null);
    Task<SystemHealthMetrics> GetSystemHealthAsync();
}

public class PerformanceMonitoringService : IPerformanceMonitoringService
{
    private readonly Meter _meter;
    private readonly ILogger<PerformanceMonitoringService> _logger;

    // Counters
    private readonly Counter<long> _requestCounter;
    private readonly Counter<long> _databaseOperationCounter;
    private readonly Counter<long> _cacheHitCounter;
    private readonly Counter<long> _cacheMissCounter;
    private readonly Counter<long> _paymentProcessingCounter;
    private readonly Counter<long> _apiKeyUsageCounter;

    // Histograms
    private readonly Histogram<double> _requestDurationHistogram;
    private readonly Histogram<double> _databaseDurationHistogram;
    private readonly Histogram<double> _paymentProcessingDurationHistogram;

    // Gauges (using ObservableGauge)
    private double _currentActiveConnections;
    private double _currentMemoryUsageMB;
    private double _currentCpuUsagePercent;

    public PerformanceMonitoringService(ILogger<PerformanceMonitoringService> logger)
    {
        _logger = logger;
        _meter = new Meter("ChthonPaymentGateway", "1.0.0");

        // Initialize counters
        _requestCounter = _meter.CreateCounter<long>(
            "chthon_requests_total",
            description: "Total number of HTTP requests");

        _databaseOperationCounter = _meter.CreateCounter<long>(
            "chthon_database_operations_total",
            description: "Total number of database operations");

        _cacheHitCounter = _meter.CreateCounter<long>(
            "chthon_cache_hits_total",
            description: "Total number of cache hits");

        _cacheMissCounter = _meter.CreateCounter<long>(
            "chthon_cache_misses_total",
            description: "Total number of cache misses");

        _paymentProcessingCounter = _meter.CreateCounter<long>(
            "chthon_payments_processed_total",
            description: "Total number of payments processed");

        _apiKeyUsageCounter = _meter.CreateCounter<long>(
            "chthon_api_key_usage_total",
            description: "Total API key usage");

        // Initialize histograms
        _requestDurationHistogram = _meter.CreateHistogram<double>(
            "chthon_request_duration_seconds",
            unit: "s",
            description: "Duration of HTTP requests in seconds");

        _databaseDurationHistogram = _meter.CreateHistogram<double>(
            "chthon_database_operation_duration_seconds",
            unit: "s",
            description: "Duration of database operations in seconds");

        _paymentProcessingDurationHistogram = _meter.CreateHistogram<double>(
            "chthon_payment_processing_duration_seconds",
            unit: "s",
            description: "Duration of payment processing in seconds");

        // Initialize observable gauges
        _meter.CreateObservableGauge(
            "chthon_active_connections",
            () => _currentActiveConnections,
            description: "Current number of active connections");

        _meter.CreateObservableGauge(
            "chthon_memory_usage_mb",
            () => _currentMemoryUsageMB,
            unit: "MB",
            description: "Current memory usage in megabytes");

        _meter.CreateObservableGauge(
            "chthon_cpu_usage_percent",
            () => _currentCpuUsagePercent,
            unit: "%",
            description: "Current CPU usage percentage");
    }

    public void RecordRequestDuration(string endpoint, string method, TimeSpan duration, string statusCode)
    {
        var tags = new TagList
        {
            ["endpoint"] = endpoint,
            ["method"] = method,
            ["status_code"] = statusCode
        };

        _requestCounter.Add(1, tags);
        _requestDurationHistogram.Record(duration.TotalSeconds, tags);

        _logger.LogDebug("Request recorded: {Method} {Endpoint} - {Duration}ms - {StatusCode}", 
                         method, endpoint, duration.TotalMilliseconds, statusCode);
    }

    public void RecordDatabaseOperation(string operation, TimeSpan duration, bool success)
    {
        var tags = new TagList
        {
            ["operation"] = operation,
            ["success"] = success.ToString()
        };

        _databaseOperationCounter.Add(1, tags);
        _databaseDurationHistogram.Record(duration.TotalSeconds, tags);

        if (duration.TotalSeconds > 1.0) // Log slow queries
        {
            _logger.LogWarning("Slow database operation: {Operation} took {Duration}ms", 
                               operation, duration.TotalMilliseconds);
        }
    }

    public void RecordCacheOperation(string operation, bool hit)
    {
        var tags = new TagList { ["operation"] = operation };

        if (hit)
        {
            _cacheHitCounter.Add(1, tags);
        }
        else
        {
            _cacheMissCounter.Add(1, tags);
        }
    }

    public void RecordPaymentProcessing(TimeSpan duration, bool success, string paymentMethod)
    {
        var tags = new TagList
        {
            ["payment_method"] = paymentMethod,
            ["success"] = success.ToString()
        };

        _paymentProcessingCounter.Add(1, tags);
        _paymentProcessingDurationHistogram.Record(duration.TotalSeconds, tags);

        if (!success)
        {
            _logger.LogWarning("Failed payment processing: {PaymentMethod} - {Duration}ms", 
                               paymentMethod, duration.TotalMilliseconds);
        }
    }

    public void RecordApiKeyUsage(string merchantId)
    {
        var tags = new TagList { ["merchant_id"] = merchantId };
        _apiKeyUsageCounter.Add(1, tags);
    }

    public void IncrementCounter(string counterName, TagList? tags = null)
    {
        // Dynamic counter creation - for custom business metrics
        var counter = _meter.CreateCounter<long>($"chthon_custom_{counterName}");
        counter.Add(1, tags ?? new TagList());
    }

    public void RecordHistogram(string histogramName, double value, TagList? tags = null)
    {
        var histogram = _meter.CreateHistogram<double>($"chthon_custom_{histogramName}");
        histogram.Record(value, tags ?? new TagList());
    }

    public void SetGauge(string gaugeName, double value, TagList? tags = null)
    {
        // For gauges, we'd typically update a field that's read by an ObservableGauge
        // This is a simplified implementation
        _logger.LogDebug("Custom gauge {GaugeName} set to {Value}", gaugeName, value);
    }

    public async Task<SystemHealthMetrics> GetSystemHealthAsync()
    {
        try
        {
            // Update current system metrics
            await UpdateSystemMetrics();

            return new SystemHealthMetrics
            {
                Timestamp = DateTimeOffset.UtcNow,
                MemoryUsageMB = _currentMemoryUsageMB,
                CpuUsagePercent = _currentCpuUsagePercent,
                ActiveConnections = (int)_currentActiveConnections,
                IsHealthy = _currentCpuUsagePercent < 80 && _currentMemoryUsageMB < 1000 // Simple health check
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get system health metrics");
            return new SystemHealthMetrics
            {
                Timestamp = DateTimeOffset.UtcNow,
                IsHealthy = false,
                ErrorMessage = ex.Message
            };
        }
    }

    private async Task UpdateSystemMetrics()
    {
        // Update memory usage
        var memoryUsage = GC.GetTotalMemory(false);
        _currentMemoryUsageMB = memoryUsage / 1024.0 / 1024.0;

        // Update CPU usage (simplified - in production use performance counters)
        using var process = Process.GetCurrentProcess();
        var startTime = DateTime.UtcNow;
        var startCpuUsage = process.TotalProcessorTime;
        
        await Task.Delay(100); // Sample for 100ms
        
        var endTime = DateTime.UtcNow;
        var endCpuUsage = process.TotalProcessorTime;
        
        var cpuUsedMs = (endCpuUsage - startCpuUsage).TotalMilliseconds;
        var totalMsPassed = (endTime - startTime).TotalMilliseconds;
        var cpuUsageTotal = cpuUsedMs / (Environment.ProcessorCount * totalMsPassed);
        
        _currentCpuUsagePercent = cpuUsageTotal * 100;

        // Active connections would be tracked by connection pool monitoring
        // This is a placeholder
        _currentActiveConnections = 0;
    }
}

/// <summary>
/// Performance monitoring middleware for ASP.NET Core
/// </summary>
public class PerformanceMonitoringMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IPerformanceMonitoringService _performanceService;
    private readonly ILogger<PerformanceMonitoringMiddleware> _logger;

    public PerformanceMonitoringMiddleware(
        RequestDelegate next,
        IPerformanceMonitoringService performanceService,
        ILogger<PerformanceMonitoringMiddleware> logger)
    {
        _next = next;
        _performanceService = performanceService;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var endpoint = $"{context.Request.Path}{context.Request.QueryString}";
        var method = context.Request.Method;

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var statusCode = context.Response.StatusCode.ToString();
            
            _performanceService.RecordRequestDuration(endpoint, method, stopwatch.Elapsed, statusCode);

            // Log slow requests
            if (stopwatch.ElapsedMilliseconds > 1000)
            {
                _logger.LogWarning("Slow request detected: {Method} {Endpoint} took {Duration}ms", 
                                   method, endpoint, stopwatch.ElapsedMilliseconds);
            }
        }
    }
}

/// <summary>
/// System health metrics data structure
/// </summary>
public class SystemHealthMetrics
{
    public DateTimeOffset Timestamp { get; set; }
    public double MemoryUsageMB { get; set; }
    public double CpuUsagePercent { get; set; }
    public int ActiveConnections { get; set; }
    public bool IsHealthy { get; set; }
    public string? ErrorMessage { get; set; }
    public Dictionary<string, object> AdditionalMetrics { get; set; } = new();
}

/// <summary>
/// Extension methods for performance monitoring
/// </summary>
public static class PerformanceMonitoringExtensions
{
    public static IServiceCollection AddPerformanceMonitoring(this IServiceCollection services)
    {
        services.AddSingleton<IPerformanceMonitoringService, PerformanceMonitoringService>();
        services.AddSingleton<Meter>(provider => new Meter("ChthonPaymentGateway", "1.0.0"));
        
        return services;
    }

    public static IApplicationBuilder UsePerformanceMonitoring(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<PerformanceMonitoringMiddleware>();
    }

    /// <summary>
    /// Extension method to track database operations with automatic performance monitoring
    /// </summary>
    public static async Task<T> WithPerformanceMonitoring<T>(
        this Task<T> task,
        IPerformanceMonitoringService performanceService,
        string operationName)
    {
        var stopwatch = Stopwatch.StartNew();
        bool success = false;
        
        try
        {
            var result = await task;
            success = true;
            return result;
        }
        catch
        {
            success = false;
            throw;
        }
        finally
        {
            stopwatch.Stop();
            performanceService.RecordDatabaseOperation(operationName, stopwatch.Elapsed, success);
        }
    }

    /// <summary>
    /// Extension method to track cache operations
    /// </summary>
    public static async Task<T?> WithCacheMonitoring<T>(
        this Task<T?> task,
        IPerformanceMonitoringService performanceService,
        string operationName) where T : class
    {
        var result = await task;
        performanceService.RecordCacheOperation(operationName, result != null);
        return result;
    }
}
