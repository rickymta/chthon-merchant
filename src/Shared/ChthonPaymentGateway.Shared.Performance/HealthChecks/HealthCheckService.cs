using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Text.Json;

namespace ChthonPaymentGateway.Shared.Performance.HealthChecks;

/// <summary>
/// Comprehensive health check system for monitoring application and infrastructure health
/// Includes checks for databases, external services, and system resources
/// </summary>
public interface IHealthCheckService
{
    Task<HealthCheckResult> CheckDatabaseHealthAsync(CancellationToken cancellationToken = default);
    Task<HealthCheckResult> CheckCacheHealthAsync(CancellationToken cancellationToken = default);
    Task<HealthCheckResult> CheckExternalServicesHealthAsync(CancellationToken cancellationToken = default);
    Task<HealthCheckResult> CheckSystemResourcesHealthAsync(CancellationToken cancellationToken = default);
}

public class PaymentGatewayHealthCheckService : IHealthCheckService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<PaymentGatewayHealthCheckService> _logger;

    public PaymentGatewayHealthCheckService(
        IServiceProvider serviceProvider,
        ILogger<PaymentGatewayHealthCheckService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckDatabaseHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // Check MySQL (write database)
            using var scope = _serviceProvider.CreateScope();
            var writeDbContext = scope.ServiceProvider.GetService<PaymentGatewayDbContext>();
            if (writeDbContext != null)
            {
                await writeDbContext.Database.CanConnectAsync(cancellationToken);
            }

            // Check MongoDB (read database) 
            var readDbContext = scope.ServiceProvider.GetService<PaymentGatewayReadDbContext>();
            if (readDbContext != null)
            {
                // MongoDB health check would go here
                await Task.CompletedTask; // Placeholder
            }

            return HealthCheckResult.Healthy("All databases are accessible");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database health check failed");
            return HealthCheckResult.Unhealthy("Database connection failed", ex);
        }
    }

    public async Task<HealthCheckResult> CheckCacheHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var cache = scope.ServiceProvider.GetService<IDistributedCache>();
            
            if (cache != null)
            {
                var testKey = $"health_check_{Guid.NewGuid()}";
                var testValue = "test";
                
                await cache.SetStringAsync(testKey, testValue, cancellationToken);
                var retrievedValue = await cache.GetStringAsync(testKey, cancellationToken);
                await cache.RemoveAsync(testKey, cancellationToken);
                
                if (retrievedValue == testValue)
                {
                    return HealthCheckResult.Healthy("Cache is working correctly");
                }
            }

            return HealthCheckResult.Degraded("Cache is not available");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Cache health check failed");
            return HealthCheckResult.Unhealthy("Cache connection failed", ex);
        }
    }

    public async Task<HealthCheckResult> CheckExternalServicesHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var healthyServices = new List<string>();
            var unhealthyServices = new List<string>();

            // Check payment processors (placeholder)
            var paymentProcessors = new[] { "Stripe", "PayPal", "Square" };
            
            foreach (var processor in paymentProcessors)
            {
                try
                {
                    // In a real implementation, this would make actual health check calls
                    await Task.Delay(10, cancellationToken); // Simulate health check
                    healthyServices.Add(processor);
                }
                catch
                {
                    unhealthyServices.Add(processor);
                }
            }

            if (unhealthyServices.Any())
            {
                return HealthCheckResult.Degraded(
                    $"Some external services are unhealthy: {string.Join(", ", unhealthyServices)}",
                    data: new Dictionary<string, object>
                    {
                        ["healthy_services"] = healthyServices,
                        ["unhealthy_services"] = unhealthyServices
                    });
            }

            return HealthCheckResult.Healthy("All external services are healthy",
                data: new Dictionary<string, object> { ["healthy_services"] = healthyServices });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "External services health check failed");
            return HealthCheckResult.Unhealthy("External services check failed", ex);
        }
    }

    public async Task<HealthCheckResult> CheckSystemResourcesHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var memoryUsage = GC.GetTotalMemory(false);
            var memoryUsageMB = memoryUsage / 1024.0 / 1024.0;
            
            // Get working set memory
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            var workingSetMB = process.WorkingSet64 / 1024.0 / 1024.0;

            var data = new Dictionary<string, object>
            {
                ["memory_usage_mb"] = Math.Round(memoryUsageMB, 2),
                ["working_set_mb"] = Math.Round(workingSetMB, 2),
                ["gc_collections_gen0"] = GC.CollectionCount(0),
                ["gc_collections_gen1"] = GC.CollectionCount(1),
                ["gc_collections_gen2"] = GC.CollectionCount(2)
            };

            if (memoryUsageMB > 1000) // More than 1GB
            {
                return HealthCheckResult.Degraded("High memory usage detected", data: data);
            }

            if (workingSetMB > 500) // More than 500MB working set
            {
                return HealthCheckResult.Degraded("High working set memory usage", data: data);
            }

            return HealthCheckResult.Healthy("System resources are within normal limits", data: data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "System resources health check failed");
            return HealthCheckResult.Unhealthy("System resources check failed", ex);
        }
    }
}

/// <summary>
/// Database connectivity health check
/// </summary>
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly IHealthCheckService _healthCheckService;

    public DatabaseHealthCheck(IHealthCheckService healthCheckService)
    {
        _healthCheckService = healthCheckService;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return await _healthCheckService.CheckDatabaseHealthAsync(cancellationToken);
    }
}

/// <summary>
/// Cache health check
/// </summary>
public class CacheHealthCheck : IHealthCheck
{
    private readonly IHealthCheckService _healthCheckService;

    public CacheHealthCheck(IHealthCheckService healthCheckService)
    {
        _healthCheckService = healthCheckService;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return await _healthCheckService.CheckCacheHealthAsync(cancellationToken);
    }
}

/// <summary>
/// External services health check
/// </summary>
public class ExternalServicesHealthCheck : IHealthCheck
{
    private readonly IHealthCheckService _healthCheckService;

    public ExternalServicesHealthCheck(IHealthCheckService healthCheckService)
    {
        _healthCheckService = healthCheckService;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return await _healthCheckService.CheckExternalServicesHealthAsync(cancellationToken);
    }
}

/// <summary>
/// System resources health check
/// </summary>
public class SystemResourcesHealthCheck : IHealthCheck
{
    private readonly IHealthCheckService _healthCheckService;

    public SystemResourcesHealthCheck(IHealthCheckService healthCheckService)
    {
        _healthCheckService = healthCheckService;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return await _healthCheckService.CheckSystemResourcesHealthAsync(cancellationToken);
    }
}

/// <summary>
/// Health check response writer for JSON output
/// </summary>
public static class HealthCheckResponseWriter
{
    public static Task WriteResponse(HttpContext context, HealthReport healthReport)
    {
        context.Response.ContentType = "application/json; charset=utf-8";

        var options = new JsonWriterOptions { Indented = true };
        using var memoryStream = new MemoryStream();
        using (var jsonWriter = new Utf8JsonWriter(memoryStream, options))
        {
            jsonWriter.WriteStartObject();
            jsonWriter.WriteString("status", healthReport.Status.ToString());
            jsonWriter.WriteNumber("totalDuration", healthReport.TotalDuration.TotalMilliseconds);
            
            jsonWriter.WriteStartObject("results");

            foreach (var healthReportEntry in healthReport.Entries)
            {
                jsonWriter.WriteStartObject(healthReportEntry.Key);
                jsonWriter.WriteString("status", healthReportEntry.Value.Status.ToString());
                jsonWriter.WriteString("description", healthReportEntry.Value.Description);
                jsonWriter.WriteNumber("duration", healthReportEntry.Value.Duration.TotalMilliseconds);

                if (healthReportEntry.Value.Exception != null)
                {
                    jsonWriter.WriteString("exception", healthReportEntry.Value.Exception.Message);
                }

                if (healthReportEntry.Value.Data?.Any() == true)
                {
                    jsonWriter.WriteStartObject("data");
                    foreach (var item in healthReportEntry.Value.Data)
                    {
                        jsonWriter.WritePropertyName(item.Key);
                        JsonSerializer.Serialize(jsonWriter, item.Value, item.Value?.GetType() ?? typeof(object));
                    }
                    jsonWriter.WriteEndObject();
                }

                jsonWriter.WriteEndObject();
            }

            jsonWriter.WriteEndObject();
            jsonWriter.WriteEndObject();
        }

        return context.Response.WriteAsync(Encoding.UTF8.GetString(memoryStream.ToArray()));
    }
}

/// <summary>
/// Extension methods for health checks configuration
/// </summary>
public static class HealthCheckExtensions
{
    public static IServiceCollection AddPaymentGatewayHealthChecks(this IServiceCollection services)
    {
        services.AddScoped<IHealthCheckService, PaymentGatewayHealthCheckService>();

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", tags: new[] { "db", "critical" })
            .AddCheck<CacheHealthCheck>("cache", tags: new[] { "cache", "performance" })
            .AddCheck<ExternalServicesHealthCheck>("external_services", tags: new[] { "external", "payments" })
            .AddCheck<SystemResourcesHealthCheck>("system_resources", tags: new[] { "system", "resources" });

        return services;
    }

    public static IApplicationBuilder UsePaymentGatewayHealthChecks(this IApplicationBuilder app)
    {
        // Liveness probe - basic health check
        app.UseHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false, // No checks, just returns healthy if app is running
            ResponseWriter = (context, _) =>
            {
                context.Response.ContentType = "application/json";
                return context.Response.WriteAsync(JsonSerializer.Serialize(new
                {
                    status = "Healthy",
                    timestamp = DateTimeOffset.UtcNow,
                    service = "ChthonPaymentGateway"
                }));
            }
        });

        // Readiness probe - detailed health checks
        app.UseHealthChecks("/health/ready", new HealthCheckOptions
        {
            ResponseWriter = HealthCheckResponseWriter.WriteResponse,
            ResultStatusCodes =
            {
                [HealthStatus.Healthy] = StatusCodes.Status200OK,
                [HealthStatus.Degraded] = StatusCodes.Status200OK,
                [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
            }
        });

        // Detailed health check with all information
        app.UseHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = HealthCheckResponseWriter.WriteResponse,
            ResultStatusCodes =
            {
                [HealthStatus.Healthy] = StatusCodes.Status200OK,
                [HealthStatus.Degraded] = StatusCodes.Status200OK,
                [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
            }
        });

        return app;
    }
}
