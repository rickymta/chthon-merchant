using MediatR;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using ChthonPaymentGateway.Shared.Domain.Repositories;

namespace ChthonPaymentGateway.Shared.Application.Behaviors;

/// <summary>
/// MediatR Pipeline Behavior for performance monitoring and metrics collection
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class PerformanceBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<PerformanceBehavior<TRequest, TResponse>> _logger;

    public PerformanceBehavior(ILogger<PerformanceBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var stopwatch = Stopwatch.StartNew();
        
        using var activity = Activity.Current?.Source.StartActivity($"MediatR.{requestName}");
        activity?.SetTag("request.type", requestName);

        try
        {
            var response = await next();
            stopwatch.Stop();

            var elapsedMilliseconds = stopwatch.ElapsedMilliseconds;
            
            // Log performance metrics
            LogPerformanceMetrics(requestName, elapsedMilliseconds);
            
            // Add performance tags to activity
            activity?.SetTag("request.duration_ms", elapsedMilliseconds);
            activity?.SetTag("request.status", "success");

            return response;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            var elapsedMilliseconds = stopwatch.ElapsedMilliseconds;
            
            _logger.LogWarning(
                "Request {RequestName} failed after {ElapsedMilliseconds}ms with error: {ErrorMessage}",
                requestName, elapsedMilliseconds, ex.Message);

            activity?.SetTag("request.duration_ms", elapsedMilliseconds);
            activity?.SetTag("request.status", "error");
            activity?.SetTag("error.message", ex.Message);
            activity?.SetTag("error.type", ex.GetType().Name);

            throw;
        }
    }

    private void LogPerformanceMetrics(string requestName, long elapsedMilliseconds)
    {
        if (elapsedMilliseconds > 10000) // > 10 seconds
        {
            _logger.LogError(
                "Extremely slow request detected: {RequestName} took {ElapsedMilliseconds}ms",
                requestName, elapsedMilliseconds);
        }
        else if (elapsedMilliseconds > 5000) // > 5 seconds
        {
            _logger.LogWarning(
                "Very slow request detected: {RequestName} took {ElapsedMilliseconds}ms",
                requestName, elapsedMilliseconds);
        }
        else if (elapsedMilliseconds > 1000) // > 1 second
        {
            _logger.LogInformation(
                "Slow request detected: {RequestName} took {ElapsedMilliseconds}ms",
                requestName, elapsedMilliseconds);
        }
        else
        {
            _logger.LogDebug(
                "Request {RequestName} completed in {ElapsedMilliseconds}ms",
                requestName, elapsedMilliseconds);
        }
    }
}

/// <summary>
/// MediatR Pipeline Behavior for transaction management
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class TransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<TransactionBehavior<TRequest, TResponse>> _logger;
    private readonly IUnitOfWork _unitOfWork;

    public TransactionBehavior(
        ILogger<TransactionBehavior<TRequest, TResponse>> logger,
        IUnitOfWork unitOfWork)
    {
        _logger = logger;
        _unitOfWork = unitOfWork;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        // Only apply transaction behavior to commands that require it
        if (request is not ITransactionalRequest)
        {
            return await next();
        }

        var requestName = typeof(TRequest).Name;
        _logger.LogDebug("Starting transaction for request: {RequestName}", requestName);

        var transactionStopwatch = Stopwatch.StartNew();
        
        return await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            _logger.LogDebug("Transaction scope established for request: {RequestName}", requestName);
            
            var response = await next();
            
            transactionStopwatch.Stop();
            _logger.LogDebug(
                "Transaction completed successfully for request: {RequestName} in {TransactionDuration}ms", 
                requestName, 
                transactionStopwatch.ElapsedMilliseconds);
            
            return response;
        }, cancellationToken: cancellationToken);
    }
}

/// <summary>
/// Interface marker for requests that require transactional behavior
/// </summary>
public interface ITransactionalRequest
{
}

/// <summary>
/// MediatR Pipeline Behavior for correlation ID management
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class CorrelationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<CorrelationBehavior<TRequest, TResponse>> _logger;

    public CorrelationBehavior(ILogger<CorrelationBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var correlationId = GetOrCreateCorrelationId();
        
        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId,
            ["RequestType"] = typeof(TRequest).Name
        });

        // Add correlation ID to current activity
        using var activity = Activity.Current?.Source.StartActivity("Request.Correlation");
        activity?.SetTag("correlation.id", correlationId);

        return await next();
    }

    private static string GetOrCreateCorrelationId()
    {
        // Try to get correlation ID from current activity or generate a new one
        var correlationId = Activity.Current?.GetBaggageItem("CorrelationId");
        
        if (string.IsNullOrEmpty(correlationId))
        {
            correlationId = Guid.NewGuid().ToString();
            Activity.Current?.SetBaggage("CorrelationId", correlationId);
        }

        return correlationId;
    }
}

/// <summary>
/// MediatR Pipeline Behavior for retry logic on transient failures
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class RetryBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<RetryBehavior<TRequest, TResponse>> _logger;
    private const int MaxRetries = 3;
    private readonly TimeSpan[] RetryDelays = { TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(1) };

    public RetryBehavior(ILogger<RetryBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        // Only apply retry logic to requests that implement IRetriableRequest
        if (request is not IRetriableRequest)
        {
            return await next();
        }

        var requestName = typeof(TRequest).Name;
        var attempts = 0;

        while (attempts <= MaxRetries)
        {
            try
            {
                return await next();
            }
            catch (Exception ex) when (IsTransientException(ex) && attempts < MaxRetries)
            {
                attempts++;
                var delay = RetryDelays[Math.Min(attempts - 1, RetryDelays.Length - 1)];
                
                _logger.LogWarning(
                    "Attempt {Attempt} failed for {RequestName}: {ErrorMessage}. Retrying in {Delay}ms...",
                    attempts, requestName, ex.Message, delay.TotalMilliseconds);

                await Task.Delay(delay, cancellationToken);
            }
        }

        // This should never be reached due to the exception handling above
        return await next();
    }

    private static bool IsTransientException(Exception ex)
    {
        // Define which exceptions should be retried
        return ex switch
        {
            TaskCanceledException => false, // Don't retry cancellation
            TimeoutException => true,
            HttpRequestException => true,
            // Add more transient exception types as needed
            _ => false
        };
    }
}

/// <summary>
/// Interface marker for requests that can be retried on transient failures
/// </summary>
public interface IRetriableRequest
{
}
