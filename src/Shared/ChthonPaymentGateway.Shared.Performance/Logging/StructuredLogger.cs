using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Context;
using Serilog.Events;
using System.Diagnostics;

namespace ChthonPaymentGateway.Shared.Performance.Logging;

/// <summary>
/// Structured logging service providing comprehensive logging capabilities
/// Supports correlation IDs, performance tracking, and security event logging
/// </summary>
public interface IStructuredLogger
{
    void LogInformation(string messageTemplate, params object[] args);
    void LogWarning(string messageTemplate, params object[] args);
    void LogError(Exception exception, string messageTemplate, params object[] args);
    void LogDebug(string messageTemplate, params object[] args);
    void LogCritical(string messageTemplate, params object[] args);
    
    void LogApiRequest(string endpoint, string method, TimeSpan duration, int statusCode, string? userId = null);
    void LogDatabaseOperation(string operation, TimeSpan duration, bool success, string? additionalInfo = null);
    void LogPaymentEvent(string eventType, string paymentId, string merchantId, decimal amount, string currency, bool success);
    void LogSecurityEvent(string eventType, string? userId, string? ipAddress, string details);
    void LogBusinessEvent(string eventType, Dictionary<string, object> properties);
    
    IDisposable BeginScope(string scopeName, Dictionary<string, object>? properties = null);
}

public class StructuredLogger : IStructuredLogger
{
    private readonly ILogger<StructuredLogger> _logger;
    private readonly Microsoft.Extensions.Logging.ILogger _microsoftLogger;

    public StructuredLogger(ILogger<StructuredLogger> logger, Microsoft.Extensions.Logging.ILogger microsoftLogger)
    {
        _logger = logger;
        _microsoftLogger = microsoftLogger;
    }

    public void LogInformation(string messageTemplate, params object[] args)
    {
        _logger.LogInformation(messageTemplate, args);
    }

    public void LogWarning(string messageTemplate, params object[] args)
    {
        _logger.LogWarning(messageTemplate, args);
    }

    public void LogError(Exception exception, string messageTemplate, params object[] args)
    {
        _logger.LogError(exception, messageTemplate, args);
    }

    public void LogDebug(string messageTemplate, params object[] args)
    {
        _logger.LogDebug(messageTemplate, args);
    }

    public void LogCritical(string messageTemplate, params object[] args)
    {
        _logger.LogCritical(messageTemplate, args);
    }

    public void LogApiRequest(string endpoint, string method, TimeSpan duration, int statusCode, string? userId = null)
    {
        using (LogContext.PushProperty("EventType", "ApiRequest"))
        using (LogContext.PushProperty("Endpoint", endpoint))
        using (LogContext.PushProperty("Method", method))
        using (LogContext.PushProperty("Duration", duration.TotalMilliseconds))
        using (LogContext.PushProperty("StatusCode", statusCode))
        using (LogContext.PushProperty("UserId", userId))
        {
            var level = statusCode >= 500 ? LogEventLevel.Error :
                       statusCode >= 400 ? LogEventLevel.Warning :
                       duration.TotalSeconds > 5 ? LogEventLevel.Warning :
                       LogEventLevel.Information;

            Log.Write(level, "API Request: {Method} {Endpoint} completed in {Duration}ms with status {StatusCode}",
                      method, endpoint, duration.TotalMilliseconds, statusCode);
        }
    }

    public void LogDatabaseOperation(string operation, TimeSpan duration, bool success, string? additionalInfo = null)
    {
        using (LogContext.PushProperty("EventType", "DatabaseOperation"))
        using (LogContext.PushProperty("Operation", operation))
        using (LogContext.PushProperty("Duration", duration.TotalMilliseconds))
        using (LogContext.PushProperty("Success", success))
        using (LogContext.PushProperty("AdditionalInfo", additionalInfo))
        {
            var level = !success ? LogEventLevel.Error :
                       duration.TotalSeconds > 2 ? LogEventLevel.Warning :
                       LogEventLevel.Debug;

            Log.Write(level, "Database Operation: {Operation} {Status} in {Duration}ms {AdditionalInfo}",
                      operation, success ? "succeeded" : "failed", duration.TotalMilliseconds, additionalInfo ?? "");
        }
    }

    public void LogPaymentEvent(string eventType, string paymentId, string merchantId, decimal amount, string currency, bool success)
    {
        using (LogContext.PushProperty("EventType", "PaymentEvent"))
        using (LogContext.PushProperty("PaymentEventType", eventType))
        using (LogContext.PushProperty("PaymentId", paymentId))
        using (LogContext.PushProperty("MerchantId", merchantId))
        using (LogContext.PushProperty("Amount", amount))
        using (LogContext.PushProperty("Currency", currency))
        using (LogContext.PushProperty("Success", success))
        {
            var level = !success ? LogEventLevel.Warning : LogEventLevel.Information;

            Log.Write(level, "Payment Event: {EventType} for payment {PaymentId} - {Amount} {Currency} - {Status}",
                      eventType, paymentId, amount, currency, success ? "Success" : "Failed");
        }
    }

    public void LogSecurityEvent(string eventType, string? userId, string? ipAddress, string details)
    {
        using (LogContext.PushProperty("EventType", "SecurityEvent"))
        using (LogContext.PushProperty("SecurityEventType", eventType))
        using (LogContext.PushProperty("UserId", userId))
        using (LogContext.PushProperty("IpAddress", ipAddress))
        using (LogContext.PushProperty("Details", details))
        {
            var level = eventType.Contains("Failed") || eventType.Contains("Blocked") ? 
                       LogEventLevel.Warning : LogEventLevel.Information;

            Log.Write(level, "Security Event: {EventType} - User: {UserId}, IP: {IpAddress} - {Details}",
                      eventType, userId ?? "Anonymous", ipAddress ?? "Unknown", details);
        }
    }

    public void LogBusinessEvent(string eventType, Dictionary<string, object> properties)
    {
        using (LogContext.PushProperty("EventType", "BusinessEvent"))
        using (LogContext.PushProperty("BusinessEventType", eventType))
        {
            foreach (var property in properties)
            {
                LogContext.PushProperty(property.Key, property.Value);
            }

            Log.Information("Business Event: {EventType} with properties {@Properties}",
                           eventType, properties);
        }
    }

    public IDisposable BeginScope(string scopeName, Dictionary<string, object>? properties = null)
    {
        var scopes = new List<IDisposable>
        {
            LogContext.PushProperty("Scope", scopeName)
        };

        if (properties != null)
        {
            scopes.AddRange(properties.Select(kvp => LogContext.PushProperty(kvp.Key, kvp.Value)));
        }

        return new CompositeDisposable(scopes);
    }
}

/// <summary>
/// Logging middleware that adds correlation IDs and request context
/// </summary>
public class CorrelationLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IStructuredLogger _logger;

    public CorrelationLoggingMiddleware(RequestDelegate next, IStructuredLogger logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = GetOrGenerateCorrelationId(context);
        var userId = context.User?.Identity?.IsAuthenticated == true 
            ? context.User.FindFirst("user_id")?.Value 
            : null;

        using (_logger.BeginScope("HttpRequest", new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId,
            ["UserId"] = userId ?? "Anonymous",
            ["IpAddress"] = context.Connection.RemoteIpAddress?.ToString() ?? "Unknown",
            ["UserAgent"] = context.Request.Headers.UserAgent.ToString(),
            ["RequestId"] = Activity.Current?.Id ?? Guid.NewGuid().ToString()
        }))
        {
            // Add correlation ID to response headers
            context.Response.Headers.Add("X-Correlation-ID", correlationId);

            var stopwatch = Stopwatch.StartNew();
            
            try
            {
                await _next(context);
            }
            finally
            {
                stopwatch.Stop();
                
                _logger.LogApiRequest(
                    context.Request.Path + context.Request.QueryString,
                    context.Request.Method,
                    stopwatch.Elapsed,
                    context.Response.StatusCode,
                    userId
                );
            }
        }
    }

    private string GetOrGenerateCorrelationId(HttpContext context)
    {
        const string correlationIdHeader = "X-Correlation-ID";
        
        if (context.Request.Headers.TryGetValue(correlationIdHeader, out var correlationId))
        {
            return correlationId.ToString();
        }

        return Guid.NewGuid().ToString();
    }
}

/// <summary>
/// Audit logging service for compliance and security requirements
/// </summary>
public interface IAuditLogger
{
    Task LogUserActionAsync(string userId, string action, object? data = null, string? ipAddress = null);
    Task LogDataAccessAsync(string userId, string dataType, string entityId, string action);
    Task LogConfigurationChangeAsync(string userId, string configType, object oldValue, object newValue);
    Task LogSecurityEventAsync(string eventType, string? userId, Dictionary<string, object> details);
}

public class AuditLogger : IAuditLogger
{
    private readonly IStructuredLogger _logger;
    private readonly IAuditLogRepository _auditRepository;

    public AuditLogger(IStructuredLogger logger, IAuditLogRepository auditRepository)
    {
        _logger = logger;
        _auditRepository = auditRepository;
    }

    public async Task LogUserActionAsync(string userId, string action, object? data = null, string? ipAddress = null)
    {
        var auditLog = new AuditLogEntry
        {
            Id = Guid.NewGuid().ToString(),
            Timestamp = DateTimeOffset.UtcNow,
            UserId = userId,
            Action = action,
            Category = "UserAction",
            Data = data != null ? System.Text.Json.JsonSerializer.Serialize(data) : null,
            IpAddress = ipAddress
        };

        await _auditRepository.SaveAsync(auditLog);

        _logger.LogInformation("User Action: {UserId} performed {Action} from {IpAddress}",
                              userId, action, ipAddress ?? "Unknown");
    }

    public async Task LogDataAccessAsync(string userId, string dataType, string entityId, string action)
    {
        var auditLog = new AuditLogEntry
        {
            Id = Guid.NewGuid().ToString(),
            Timestamp = DateTimeOffset.UtcNow,
            UserId = userId,
            Action = action,
            Category = "DataAccess",
            Data = System.Text.Json.JsonSerializer.Serialize(new { DataType = dataType, EntityId = entityId })
        };

        await _auditRepository.SaveAsync(auditLog);

        _logger.LogInformation("Data Access: {UserId} {Action} {DataType} {EntityId}",
                              userId, action, dataType, entityId);
    }

    public async Task LogConfigurationChangeAsync(string userId, string configType, object oldValue, object newValue)
    {
        var auditLog = new AuditLogEntry
        {
            Id = Guid.NewGuid().ToString(),
            Timestamp = DateTimeOffset.UtcNow,
            UserId = userId,
            Action = "ConfigurationChange",
            Category = "Configuration",
            Data = System.Text.Json.JsonSerializer.Serialize(new { 
                ConfigType = configType, 
                OldValue = oldValue, 
                NewValue = newValue 
            })
        };

        await _auditRepository.SaveAsync(auditLog);

        _logger.LogWarning("Configuration Change: {UserId} changed {ConfigType} from {OldValue} to {NewValue}",
                          userId, configType, oldValue, newValue);
    }

    public async Task LogSecurityEventAsync(string eventType, string? userId, Dictionary<string, object> details)
    {
        var auditLog = new AuditLogEntry
        {
            Id = Guid.NewGuid().ToString(),
            Timestamp = DateTimeOffset.UtcNow,
            UserId = userId,
            Action = eventType,
            Category = "Security",
            Data = System.Text.Json.JsonSerializer.Serialize(details)
        };

        await _auditRepository.SaveAsync(auditLog);

        _logger.LogSecurityEvent(eventType, userId, details.GetValueOrDefault("IpAddress")?.ToString(), 
                                System.Text.Json.JsonSerializer.Serialize(details));
    }
}

// Supporting classes
public class CompositeDisposable : IDisposable
{
    private readonly List<IDisposable> _disposables;

    public CompositeDisposable(List<IDisposable> disposables)
    {
        _disposables = disposables;
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable?.Dispose();
        }
    }
}

public class AuditLogEntry
{
    public string Id { get; set; } = string.Empty;
    public DateTimeOffset Timestamp { get; set; }
    public string? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Data { get; set; }
    public string? IpAddress { get; set; }
}

public interface IAuditLogRepository
{
    Task SaveAsync(AuditLogEntry auditLog);
    Task<IEnumerable<AuditLogEntry>> GetByUserAsync(string userId, DateTimeOffset from, DateTimeOffset to);
    Task<IEnumerable<AuditLogEntry>> GetByCategoryAsync(string category, DateTimeOffset from, DateTimeOffset to);
}

/// <summary>
/// Extension methods for logging configuration
/// </summary>
public static class LoggingExtensions
{
    public static IServiceCollection AddStructuredLogging(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure Serilog
        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "ChthonPaymentGateway")
            .Enrich.WithProperty("Environment", Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development")
            .CreateLogger();

        services.AddLogging(builder =>
        {
            builder.ClearProviders();
            builder.AddSerilog();
        });

        services.AddScoped<IStructuredLogger, StructuredLogger>();
        services.AddScoped<IAuditLogger, AuditLogger>();

        return services;
    }

    public static IApplicationBuilder UseStructuredLogging(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<CorrelationLoggingMiddleware>();
    }
}
