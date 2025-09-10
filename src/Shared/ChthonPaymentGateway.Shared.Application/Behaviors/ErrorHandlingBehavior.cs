using MediatR;
using Microsoft.Extensions.Logging;
using System.Net;

namespace ChthonPaymentGateway.Shared.Application.Behaviors;

/// <summary>
/// MediatR Pipeline Behavior for handling exceptions and converting them to appropriate responses
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class ErrorHandlingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<ErrorHandlingBehavior<TRequest, TResponse>> _logger;

    public ErrorHandlingBehavior(ILogger<ErrorHandlingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        try
        {
            return await next();
        }
        catch (Exception ex)
        {
            var requestName = typeof(TRequest).Name;
            _logger.LogError(ex, "Error handling request {RequestName}: {ErrorMessage}", requestName, ex.Message);

            // Re-throw the exception to be handled by the global exception handler
            // The global handler will convert exceptions to appropriate HTTP responses
            throw;
        }
    }
}

/// <summary>
/// Custom exceptions for the payment gateway domain
/// </summary>
namespace ChthonPaymentGateway.Shared.Application.Exceptions
{
    /// <summary>
    /// Base exception class for domain-specific exceptions
    /// </summary>
    public abstract class DomainException : Exception
    {
        public string ErrorCode { get; }
        public HttpStatusCode StatusCode { get; }

        protected DomainException(string errorCode, string message, HttpStatusCode statusCode = HttpStatusCode.BadRequest) 
            : base(message)
        {
            ErrorCode = errorCode;
            StatusCode = statusCode;
        }

        protected DomainException(string errorCode, string message, Exception innerException, HttpStatusCode statusCode = HttpStatusCode.BadRequest) 
            : base(message, innerException)
        {
            ErrorCode = errorCode;
            StatusCode = statusCode;
        }
    }

    /// <summary>
    /// Exception thrown when a requested entity is not found
    /// </summary>
    public class EntityNotFoundException : DomainException
    {
        public EntityNotFoundException(string entityType, string entityId) 
            : base("ENTITY_NOT_FOUND", $"{entityType} with ID '{entityId}' was not found.", HttpStatusCode.NotFound)
        {
        }
    }

    /// <summary>
    /// Exception thrown when a business rule is violated
    /// </summary>
    public class BusinessRuleViolationException : DomainException
    {
        public BusinessRuleViolationException(string rule, string message) 
            : base($"BUSINESS_RULE_VIOLATION_{rule.ToUpper()}", message, HttpStatusCode.BadRequest)
        {
        }
    }

    /// <summary>
    /// Exception thrown when a payment operation fails
    /// </summary>
    public class PaymentException : DomainException
    {
        public string? PaymentId { get; }
        public string? TransactionId { get; }

        public PaymentException(string errorCode, string message, string? paymentId = null, string? transactionId = null) 
            : base($"PAYMENT_{errorCode}", message, HttpStatusCode.BadRequest)
        {
            PaymentId = paymentId;
            TransactionId = transactionId;
        }
    }

    /// <summary>
    /// Exception thrown when insufficient funds are available
    /// </summary>
    public class InsufficientFundsException : PaymentException
    {
        public decimal AvailableAmount { get; }
        public decimal RequestedAmount { get; }

        public InsufficientFundsException(decimal availableAmount, decimal requestedAmount, string? accountId = null) 
            : base("INSUFFICIENT_FUNDS", 
                  $"Insufficient funds. Available: {availableAmount}, Requested: {requestedAmount}", 
                  accountId)
        {
            AvailableAmount = availableAmount;
            RequestedAmount = requestedAmount;
        }
    }

    /// <summary>
    /// Exception thrown when a merchant is not authorized for an operation
    /// </summary>
    public class MerchantAuthorizationException : DomainException
    {
        public string MerchantId { get; }

        public MerchantAuthorizationException(string merchantId, string operation) 
            : base("MERCHANT_NOT_AUTHORIZED", 
                  $"Merchant '{merchantId}' is not authorized for operation: {operation}", 
                  HttpStatusCode.Forbidden)
        {
            MerchantId = merchantId;
        }
    }

    /// <summary>
    /// Exception thrown when a transaction limit is exceeded
    /// </summary>
    public class TransactionLimitExceededException : DomainException
    {
        public decimal Limit { get; }
        public decimal AttemptedAmount { get; }
        public string LimitType { get; }

        public TransactionLimitExceededException(decimal limit, decimal attemptedAmount, string limitType) 
            : base("TRANSACTION_LIMIT_EXCEEDED", 
                  $"{limitType} limit of {limit} exceeded. Attempted amount: {attemptedAmount}", 
                  HttpStatusCode.BadRequest)
        {
            Limit = limit;
            AttemptedAmount = attemptedAmount;
            LimitType = limitType;
        }
    }

    /// <summary>
    /// Exception thrown when a fraud check fails
    /// </summary>
    public class FraudDetectedException : DomainException
    {
        public string? TransactionId { get; }
        public string RiskLevel { get; }
        public List<string> RiskFactors { get; }

        public FraudDetectedException(string riskLevel, List<string> riskFactors, string? transactionId = null) 
            : base("FRAUD_DETECTED", 
                  $"Potential fraud detected. Risk level: {riskLevel}", 
                  HttpStatusCode.Forbidden)
        {
            TransactionId = transactionId;
            RiskLevel = riskLevel;
            RiskFactors = riskFactors;
        }
    }

    /// <summary>
    /// Exception thrown when rate limiting is triggered
    /// </summary>
    public class RateLimitExceededException : DomainException
    {
        public TimeSpan RetryAfter { get; }

        public RateLimitExceededException(TimeSpan retryAfter) 
            : base("RATE_LIMIT_EXCEEDED", 
                  $"Rate limit exceeded. Retry after {retryAfter.TotalSeconds} seconds.", 
                  HttpStatusCode.TooManyRequests)
        {
            RetryAfter = retryAfter;
        }
    }

    /// <summary>
    /// Exception thrown when an external service is unavailable
    /// </summary>
    public class ExternalServiceUnavailableException : DomainException
    {
        public string ServiceName { get; }

        public ExternalServiceUnavailableException(string serviceName, string? additionalInfo = null) 
            : base("EXTERNAL_SERVICE_UNAVAILABLE", 
                  $"External service '{serviceName}' is currently unavailable. {additionalInfo}", 
                  HttpStatusCode.ServiceUnavailable)
        {
            ServiceName = serviceName;
        }
    }

    /// <summary>
    /// Exception thrown when concurrency conflicts occur
    /// </summary>
    public class ConcurrencyException : DomainException
    {
        public string EntityType { get; }
        public string EntityId { get; }

        public ConcurrencyException(string entityType, string entityId) 
            : base("CONCURRENCY_CONFLICT", 
                  $"Concurrency conflict detected for {entityType} with ID '{entityId}'. The entity was modified by another process.", 
                  HttpStatusCode.Conflict)
        {
            EntityType = entityType;
            EntityId = entityId;
        }
    }

    /// <summary>
    /// Exception thrown when idempotency key conflicts occur
    /// </summary>
    public class IdempotencyKeyConflictException : DomainException
    {
        public string IdempotencyKey { get; }

        public IdempotencyKeyConflictException(string idempotencyKey) 
            : base("IDEMPOTENCY_KEY_CONFLICT", 
                  $"Idempotency key '{idempotencyKey}' has already been used with different request parameters.", 
                  HttpStatusCode.BadRequest)
        {
            IdempotencyKey = idempotencyKey;
        }
    }
}

/// <summary>
/// Error response model for API responses
/// </summary>
public class ErrorResponse
{
    public string ErrorCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? TraceId { get; set; }
    public Dictionary<string, object>? AdditionalData { get; set; }
}

/// <summary>
/// Validation error response model
/// </summary>
public class ValidationErrorResponse : ErrorResponse
{
    public List<ValidationErrorDetail> ValidationErrors { get; set; } = new();
}

/// <summary>
/// Individual validation error detail
/// </summary>
public class ValidationErrorDetail
{
    public string PropertyName { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public object? AttemptedValue { get; set; }
}
