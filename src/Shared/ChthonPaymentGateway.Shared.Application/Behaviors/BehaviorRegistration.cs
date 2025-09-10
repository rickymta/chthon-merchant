using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ChthonPaymentGateway.Shared.Application.Behaviors;

/// <summary>
/// Extension methods for registering MediatR pipeline behaviors
/// </summary>
public static class MediatRBehaviorExtensions
{
    /// <summary>
    /// Registers all MediatR pipeline behaviors in the correct order
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddMediatRBehaviors(this IServiceCollection services)
    {
        // Register behaviors in execution order (innermost to outermost)
        // The order is important for proper pipeline execution

        // 1. Correlation - should be first to establish context
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CorrelationBehavior<,>));

        // 2. Logging - early to capture all activity
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));

        // 3. Performance monitoring - to measure total execution time
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(PerformanceBehavior<,>));

        // 4. Error handling - to catch and handle exceptions
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ErrorHandlingBehavior<,>));

        // 5. Validation - validate input before processing
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        // 6. Caching - check cache before processing queries
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CachingBehavior<,>));

        // 7. Cache invalidation - invalidate cache after commands
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CacheInvalidationBehavior<,>));

        // 8. Transaction management - manage database transactions
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));

        // 9. Retry logic - retry on transient failures (closest to handler)
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RetryBehavior<,>));

        // 10. Request/Response logging - detailed logging for development
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RequestResponseLoggingBehavior<,>));

        return services;
    }

    /// <summary>
    /// Registers MediatR behaviors for production environment (minimal logging)
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddMediatRBehaviorsForProduction(this IServiceCollection services)
    {
        // Production-optimized behavior registration (excludes detailed request/response logging)
        
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CorrelationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(PerformanceBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ErrorHandlingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CachingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CacheInvalidationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RetryBehavior<,>));

        return services;
    }

    /// <summary>
    /// Registers MediatR behaviors for development environment (includes detailed logging)
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddMediatRBehaviorsForDevelopment(this IServiceCollection services)
    {
        // Development-optimized behavior registration (includes all behaviors)
        return services.AddMediatRBehaviors();
    }

    /// <summary>
    /// Registers only essential MediatR behaviors for testing
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddMediatRBehaviorsForTesting(this IServiceCollection services)
    {
        // Testing-optimized behavior registration (minimal behaviors)
        
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ErrorHandlingBehavior<,>));

        return services;
    }
}

/// <summary>
/// Configuration options for MediatR pipeline behaviors
/// </summary>
public class MediatRBehaviorOptions
{
    /// <summary>
    /// Whether to enable detailed request/response logging
    /// </summary>
    public bool EnableDetailedLogging { get; set; } = false;

    /// <summary>
    /// Whether to enable caching behavior
    /// </summary>
    public bool EnableCaching { get; set; } = true;

    /// <summary>
    /// Whether to enable retry behavior
    /// </summary>
    public bool EnableRetry { get; set; } = true;

    /// <summary>
    /// Whether to enable performance monitoring
    /// </summary>
    public bool EnablePerformanceMonitoring { get; set; } = true;

    /// <summary>
    /// Whether to enable transaction behavior
    /// </summary>
    public bool EnableTransactionBehavior { get; set; } = true;

    /// <summary>
    /// Performance threshold in milliseconds for logging warnings
    /// </summary>
    public int PerformanceWarningThresholdMs { get; set; } = 1000;

    /// <summary>
    /// Maximum number of retry attempts
    /// </summary>
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>
    /// Default cache duration for cacheable queries
    /// </summary>
    public TimeSpan DefaultCacheDuration { get; set; } = TimeSpan.FromMinutes(5);
}

/// <summary>
/// Conditional MediatR behavior registration based on configuration
/// </summary>
public static class ConditionalBehaviorRegistration
{
    /// <summary>
    /// Registers MediatR behaviors based on configuration options
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="options">Behavior options</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddMediatRBehaviors(this IServiceCollection services, MediatRBehaviorOptions options)
    {
        // Always register essential behaviors
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CorrelationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ErrorHandlingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        // Conditionally register optional behaviors
        if (options.EnablePerformanceMonitoring)
        {
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(PerformanceBehavior<,>));
        }

        if (options.EnableCaching)
        {
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CachingBehavior<,>));
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CacheInvalidationBehavior<,>));
        }

        if (options.EnableTransactionBehavior)
        {
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
        }

        if (options.EnableRetry)
        {
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RetryBehavior<,>));
        }

        if (options.EnableDetailedLogging)
        {
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RequestResponseLoggingBehavior<,>));
        }

        // Register the options for injection
        services.Configure<MediatRBehaviorOptions>(opts =>
        {
            opts.EnableDetailedLogging = options.EnableDetailedLogging;
            opts.EnableCaching = options.EnableCaching;
            opts.EnableRetry = options.EnableRetry;
            opts.EnablePerformanceMonitoring = options.EnablePerformanceMonitoring;
            opts.EnableTransactionBehavior = options.EnableTransactionBehavior;
            opts.PerformanceWarningThresholdMs = options.PerformanceWarningThresholdMs;
            opts.MaxRetryAttempts = options.MaxRetryAttempts;
            opts.DefaultCacheDuration = options.DefaultCacheDuration;
        });

        return services;
    }
}
