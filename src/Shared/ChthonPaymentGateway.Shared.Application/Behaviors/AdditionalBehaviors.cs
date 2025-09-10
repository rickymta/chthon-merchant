using MediatR;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace ChthonPaymentGateway.Shared.Application.Behaviors;

/// <summary>
/// Correlation behavior to manage correlation IDs across requests
/// This ensures traceability across distributed services
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class CorrelationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<CorrelationBehavior<TRequest, TResponse>> _logger;
    private const string CorrelationIdKey = "CorrelationId";

    public CorrelationBehavior(ILogger<CorrelationBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Get or create correlation ID
        var correlationId = Activity.Current?.Id ?? Guid.NewGuid().ToString();

        // Set correlation ID in activity tags
        Activity.Current?.SetTag(CorrelationIdKey, correlationId);

        // Log correlation ID establishment
        _logger.LogDebug(
            "Established correlation ID {CorrelationId} for request {RequestType}",
            correlationId,
            typeof(TRequest).Name);

        try
        {
            var response = await next();
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Request {RequestType} failed with correlation ID {CorrelationId}",
                typeof(TRequest).Name,
                correlationId);
            throw;
        }
    }
}

/// <summary>
/// Cache invalidation behavior for commands that affect cached data
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class CacheInvalidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ICacheInvalidationService _cacheInvalidationService;
    private readonly ILogger<CacheInvalidationBehavior<TRequest, TResponse>> _logger;

    public CacheInvalidationBehavior(
        ICacheInvalidationService cacheInvalidationService,
        ILogger<CacheInvalidationBehavior<TRequest, TResponse>> logger)
    {
        _cacheInvalidationService = cacheInvalidationService ?? throw new ArgumentNullException(nameof(cacheInvalidationService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var response = await next();

        // Only invalidate cache for commands (not queries)
        if (request is ICacheInvalidatingCommand invalidatingCommand)
        {
            try
            {
                await _cacheInvalidationService.InvalidateAsync(
                    invalidatingCommand.GetCacheKeysToInvalidate(),
                    cancellationToken);

                _logger.LogDebug(
                    "Cache invalidated for command {CommandType} with keys: {CacheKeys}",
                    typeof(TRequest).Name,
                    string.Join(", ", invalidatingCommand.GetCacheKeysToInvalidate()));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Failed to invalidate cache for command {CommandType}",
                    typeof(TRequest).Name);
                // Don't throw - cache invalidation failure shouldn't fail the command
            }
        }

        return response;
    }
}

/// <summary>
/// Transaction behavior for commands that require database transactions
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class TransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IWriteDbContext _writeDbContext;
    private readonly ILogger<TransactionBehavior<TRequest, TResponse>> _logger;

    public TransactionBehavior(
        IWriteDbContext writeDbContext,
        ILogger<TransactionBehavior<TRequest, TResponse>> logger)
    {
        _writeDbContext = writeDbContext ?? throw new ArgumentNullException(nameof(writeDbContext));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Only use transactions for commands that explicitly require them
        if (request is not ITransactionalCommand)
        {
            return await next();
        }

        var transactionId = Guid.NewGuid().ToString();
        
        _logger.LogDebug(
            "Starting transaction {TransactionId} for command {CommandType}",
            transactionId,
            typeof(TRequest).Name);

        await using var transaction = await _writeDbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var response = await next();

            await _writeDbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogDebug(
                "Transaction {TransactionId} committed for command {CommandType}",
                transactionId,
                typeof(TRequest).Name);

            return response;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);

            _logger.LogError(ex,
                "Transaction {TransactionId} rolled back for command {CommandType}",
                transactionId,
                typeof(TRequest).Name);

            throw;
        }
    }
}

/// <summary>
/// Retry behavior for handling transient failures
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class RetryBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<RetryBehavior<TRequest, TResponse>> _logger;
    private const int MaxRetryAttempts = 3;
    private static readonly TimeSpan[] RetryDelays = { TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(1) };

    public RetryBehavior(ILogger<RetryBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Only retry for requests that explicitly support it
        if (request is not IRetryableRequest)
        {
            return await next();
        }

        var attempt = 0;
        while (true)
        {
            try
            {
                return await next();
            }
            catch (Exception ex) when (attempt < MaxRetryAttempts && IsTransientFailure(ex))
            {
                attempt++;
                var delay = RetryDelays[attempt - 1];

                _logger.LogWarning(
                    "Attempt {Attempt} failed for request {RequestType}: {Exception}. Retrying in {Delay}ms",
                    attempt,
                    typeof(TRequest).Name,
                    ex.Message,
                    delay.TotalMilliseconds);

                await Task.Delay(delay, cancellationToken);
            }
        }
    }

    private static bool IsTransientFailure(Exception exception)
    {
        // Define transient failure conditions
        return exception switch
        {
            TimeoutException => true,
            HttpRequestException => true,
            OperationCanceledException => false, // Don't retry cancellation
            _ when exception.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase) => true,
            _ when exception.Message.Contains("network", StringComparison.OrdinalIgnoreCase) => true,
            _ => false
        };
    }
}

/// <summary>
/// Detailed request/response logging behavior for development and debugging
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class RequestResponseLoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<RequestResponseLoggingBehavior<TRequest, TResponse>> _logger;

    public RequestResponseLoggingBehavior(ILogger<RequestResponseLoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestType = typeof(TRequest).Name;
        var responseType = typeof(TResponse).Name;

        // Log request details (be careful with sensitive data)
        _logger.LogDebug(
            "Handling {RequestType} -> {ResponseType}. Request: {Request}",
            requestType,
            responseType,
            SanitizeForLogging(request));

        try
        {
            var response = await next();

            // Log response details (be careful with sensitive data)
            _logger.LogDebug(
                "Successfully handled {RequestType}. Response: {Response}",
                requestType,
                SanitizeForLogging(response));

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error handling {RequestType}",
                requestType);
            throw;
        }
    }

    private static object SanitizeForLogging(object obj)
    {
        if (obj == null) return "null";

        // For development - you might want to serialize the object
        // But be very careful about sensitive data like passwords, tokens, etc.
        var type = obj.GetType();
        
        // Simple sanitization - just return type name for sensitive types
        if (type.Name.Contains("Password", StringComparison.OrdinalIgnoreCase) ||
            type.Name.Contains("Token", StringComparison.OrdinalIgnoreCase) ||
            type.Name.Contains("Secret", StringComparison.OrdinalIgnoreCase))
        {
            return "[REDACTED]";
        }

        // For other types, you could serialize them (but be careful about circular references)
        return $"{type.Name} object";
    }
}

// Marker interfaces for behavior control

/// <summary>
/// Marker interface for commands that invalidate cache
/// </summary>
public interface ICacheInvalidatingCommand
{
    /// <summary>
    /// Gets the cache keys that should be invalidated after this command executes
    /// </summary>
    /// <returns>Collection of cache keys to invalidate</returns>
    IEnumerable<string> GetCacheKeysToInvalidate();
}

/// <summary>
/// Marker interface for commands that require database transactions
/// </summary>
public interface ITransactionalCommand
{
    // Marker interface - no members needed
}

/// <summary>
/// Marker interface for requests that can be retried on transient failures
/// </summary>
public interface IRetryableRequest
{
    // Marker interface - no members needed
}

/// <summary>
/// Interface for cache invalidation service
/// </summary>
public interface ICacheInvalidationService
{
    /// <summary>
    /// Invalidates the specified cache keys
    /// </summary>
    /// <param name="cacheKeys">Cache keys to invalidate</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Task representing the operation</returns>
    Task InvalidateAsync(IEnumerable<string> cacheKeys, CancellationToken cancellationToken = default);
}

/// <summary>
/// Interface for write database context
/// </summary>
public interface IWriteDbContext
{
    /// <summary>
    /// Database context database property
    /// </summary>
    Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade Database { get; }

    /// <summary>
    /// Saves changes to the database
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of entries written to the database</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
