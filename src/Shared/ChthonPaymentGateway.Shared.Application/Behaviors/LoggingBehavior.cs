using MediatR;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using ChthonPaymentGateway.Shared.Application.Services;

namespace ChthonPaymentGateway.Shared.Application.Behaviors;

/// <summary>
/// MediatR Pipeline Behavior for logging request/response and performance monitoring
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;
    private readonly IDataSanitizationService _sanitizationService;

    public LoggingBehavior(
        ILogger<LoggingBehavior<TRequest, TResponse>> logger,
        IDataSanitizationService sanitizationService)
    {
        _logger = logger;
        _sanitizationService = sanitizationService;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var requestId = Guid.NewGuid();

        _logger.LogInformation(
            "Starting request {RequestName} with ID {RequestId}",
            requestName, requestId);

        var stopwatch = Stopwatch.StartNew();
        TResponse response;

        try
        {
            response = await next();
            stopwatch.Stop();

            _logger.LogInformation(
                "Completed request {RequestName} with ID {RequestId} in {ElapsedMilliseconds}ms",
                requestName, requestId, stopwatch.ElapsedMilliseconds);

            // Log performance warning for slow requests (> 5 seconds)
            if (stopwatch.ElapsedMilliseconds > 5000)
            {
                _logger.LogWarning(
                    "Slow request detected: {RequestName} with ID {RequestId} took {ElapsedMilliseconds}ms",
                    requestName, requestId, stopwatch.ElapsedMilliseconds);
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            
            _logger.LogError(ex,
                "Request {RequestName} with ID {RequestId} failed after {ElapsedMilliseconds}ms",
                requestName, requestId, stopwatch.ElapsedMilliseconds);
            
            throw;
        }

        return response;
    }
}

/// <summary>
/// MediatR Pipeline Behavior for detailed request/response logging in development
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class RequestResponseLoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<RequestResponseLoggingBehavior<TRequest, TResponse>> _logger;

    public RequestResponseLoggingBehavior(ILogger<RequestResponseLoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var requestId = Guid.NewGuid();

        // Log request details (be careful with sensitive data)
        _logger.LogDebug(
            "Handling {RequestName} with ID {RequestId}. Request: {@Request}",
            requestName, requestId, SanitizeRequest(request));

        var response = await next();

        // Log response details (be careful with sensitive data)
        _logger.LogDebug(
            "Handled {RequestName} with ID {RequestId}. Response: {@Response}",
            requestName, requestId, SanitizeResponse(response));

        return response;
    }

    private object SanitizeRequest(TRequest request)
    {
        return _sanitizationService.SanitizeObject(request);
    }

    private object SanitizeResponse(TResponse response)
    {
        return _sanitizationService.SanitizeObject(response);
    }
}
