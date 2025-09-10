using ChthonPaymentGateway.Shared.Domain.EventSourcing;

namespace ChthonPaymentGateway.Shared.Domain.Sagas;

/// <summary>
/// Base interface for all saga orchestrators
/// Manages long-running business processes across multiple services
/// </summary>
public interface ISagaOrchestrator
{
    /// <summary>
    /// Unique identifier for the saga instance
    /// </summary>
    Guid SagaId { get; }
    
    /// <summary>
    /// Current state of the saga
    /// </summary>
    SagaState State { get; }
    
    /// <summary>
    /// Correlation ID for tracing the saga across services
    /// </summary>
    string CorrelationId { get; }
    
    /// <summary>
    /// Timestamp when the saga was created
    /// </summary>
    DateTime CreatedAt { get; }
    
    /// <summary>
    /// Timestamp when the saga was last updated
    /// </summary>
    DateTime UpdatedAt { get; }
    
    /// <summary>
    /// Current step in the saga workflow
    /// </summary>
    int CurrentStep { get; }
    
    /// <summary>
    /// Total number of steps in the saga
    /// </summary>
    int TotalSteps { get; }
    
    /// <summary>
    /// Metadata for the saga instance
    /// </summary>
    Dictionary<string, object> Metadata { get; }
}

/// <summary>
/// Saga state enumeration
/// </summary>
public enum SagaState
{
    NotStarted,
    InProgress,
    Completed,
    Failed,
    Compensating,
    Compensated,
    Cancelled
}

/// <summary>
/// Base class for saga orchestrators
/// Implements the Saga pattern for distributed transactions
/// </summary>
public abstract class SagaOrchestratorBase : ISagaOrchestrator
{
    protected SagaOrchestratorBase()
    {
        SagaId = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
        State = SagaState.NotStarted;
        CurrentStep = 0;
        Metadata = new Dictionary<string, object>();
    }

    public Guid SagaId { get; set; }
    private Guid _correlationId;
    public Guid CorrelationId 
    { 
        get => _correlationId;
        set => _correlationId = value;
    }
    public SagaState State { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int CurrentStep { get; set; }
    public abstract int TotalSteps { get; }
    public Dictionary<string, object> Metadata { get; set; } = new();
    
    string ISagaOrchestrator.CorrelationId => CorrelationId.ToString();

    /// <summary>
    /// Update saga state and timestamp
    /// </summary>
    public void UpdateState(SagaState newState)
    {
        State = newState;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Move to next step
    /// </summary>
    public void NextStep()
    {
        CurrentStep++;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Add metadata to saga
    /// </summary>
    public void AddMetadata(string key, object value)
    {
        Metadata[key] = value;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Check if saga is complete
    /// </summary>
    public bool IsComplete => CurrentStep >= TotalSteps || State == SagaState.Completed;

    /// <summary>
    /// Check if saga needs compensation
    /// </summary>
    public bool NeedsCompensation => State == SagaState.Failed && CurrentStep > 0;
}

/// <summary>
/// Payment processing saga for handling complex payment workflows
/// Orchestrates order creation, payment processing, and settlement
/// </summary>
public class PaymentProcessingSaga : SagaOrchestratorBase
{
    public override int TotalSteps => 5;
    
    // Saga data properties
    public Guid OrderId { get; set; }
    public Guid MerchantId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public Guid PaymentId { get; set; }
    public string? PaymentGatewayTransactionId { get; set; }
    
    // Compensation data
    public List<CompensationAction> CompensationActions { get; set; } = new();
}

/// <summary>
/// Refund processing saga for handling refund workflows
/// Manages refund requests, validations, and processing
/// </summary>
public class RefundProcessingSaga : SagaOrchestratorBase
{
    public override int TotalSteps => 4;
    
    // Saga data properties
    public Guid OriginalPaymentId { get; set; }
    public Guid RefundId { get; set; }
    public decimal RefundAmount { get; set; }
    public string RefundReason { get; set; } = string.Empty;
    public Guid RequestedBy { get; set; }
    public bool IsPartialRefund => RefundAmount > 0 && RefundAmount < OriginalAmount;
    public decimal OriginalAmount { get; set; }
}

/// <summary>
/// Settlement processing saga for batch settlement operations
/// Handles merchant settlement calculations and transfers
/// </summary>
public class SettlementProcessingSaga : SagaOrchestratorBase
{
    public override int TotalSteps => 6;
    
    // Saga data properties
    public Guid MerchantId { get; set; }
    public DateTime SettlementPeriodStart { get; set; }
    public DateTime SettlementPeriodEnd { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal FeesAmount { get; set; }
    public decimal NetAmount { get; set; }
    public List<Guid> PaymentIds { get; set; } = new();
    public Guid SettlementId { get; set; }
    public string? BankTransferReference { get; set; }
}

/// <summary>
/// Represents a compensation action for saga rollback
/// </summary>
public class CompensationAction
{
    public Guid ActionId { get; set; } = Guid.NewGuid();
    public string ActionType { get; set; } = string.Empty;
    public Dictionary<string, object> Parameters { get; set; } = new();
    public bool IsExecuted { get; set; }
    public DateTime? ExecutedAt { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Saga repository interface for persistence
/// </summary>
public interface ISagaRepository<TSaga> where TSaga : class, ISagaOrchestrator
{
    Task<TSaga?> GetAsync(Guid sagaId, CancellationToken cancellationToken = default);
    Task SaveAsync(TSaga saga, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid sagaId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TSaga>> GetByStateAsync(SagaState state, CancellationToken cancellationToken = default);
    Task<IEnumerable<TSaga>> GetExpiredSagasAsync(TimeSpan timeout, CancellationToken cancellationToken = default);
}

/// <summary>
/// Saga workflow manager for payment processing
/// Manages the state transitions and orchestrates the payment flow
/// </summary>
public class PaymentProcessingWorkflow
{
    /// <summary>
    /// Process payment initiation step
    /// </summary>
    public static Task<SagaTransitionResult> HandlePaymentInitiated(
        PaymentProcessingSaga saga, 
        PaymentInitiatedEvent eventData)
    {
        saga.OrderId = eventData.OrderId;
        saga.MerchantId = eventData.MerchantId;
        saga.Amount = eventData.Amount;
        saga.Currency = eventData.Currency;
        saga.PaymentMethod = eventData.PaymentMethod;
        saga.UpdateState(SagaState.InProgress);
        saga.NextStep(); // Step 1: Payment initiated

        var result = new SagaTransitionResult
        {
            IsSuccess = true,
            NextCommands = new List<object>
            {
                new ValidateOrderCommand(saga.OrderId, saga.MerchantId, saga.CorrelationId)
            }
        };
        
        return Task.FromResult(result);
    }

    /// <summary>
    /// Process order validation step
    /// </summary>
    public static Task<SagaTransitionResult> HandleOrderValidated(
        PaymentProcessingSaga saga, 
        OrderValidatedEvent eventData)
    {
        if (!eventData.IsValid)
        {
            saga.UpdateState(SagaState.Failed);
            saga.AddMetadata("FailureReason", "Order validation failed");
            
            return Task.FromResult(new SagaTransitionResult
            {
                IsSuccess = false,
                ErrorMessage = "Order validation failed"
            });
        }

        saga.NextStep(); // Step 2: Order validated

        return Task.FromResult(new SagaTransitionResult
        {
            IsSuccess = true,
            NextCommands = new List<object>
            {
                new ProcessPaymentCommand(saga.OrderId, saga.Amount, saga.Currency, saga.PaymentMethod, saga.CorrelationId)
            }
        });
    }

    /// <summary>
    /// Process payment completion step
    /// </summary>
    public static Task<SagaTransitionResult> HandlePaymentProcessed(
        PaymentProcessingSaga saga, 
        PaymentProcessedEvent eventData)
    {
        saga.PaymentId = eventData.PaymentId;
        saga.PaymentGatewayTransactionId = eventData.TransactionId;
        saga.NextStep(); // Step 3: Payment processed

        return Task.FromResult(new SagaTransitionResult
        {
            IsSuccess = true,
            NextCommands = new List<object>
            {
                new NotifyPaymentSuccessCommand(saga.OrderId, saga.PaymentId, saga.CorrelationId)
            }
        });
    }

    /// <summary>
    /// Handle payment failure
    /// </summary>
    public static Task<SagaTransitionResult> HandlePaymentFailed(
        PaymentProcessingSaga saga, 
        PaymentFailedEvent eventData)
    {
        saga.UpdateState(SagaState.Failed);
        saga.AddMetadata("FailureReason", eventData.Reason);

        return Task.FromResult(new SagaTransitionResult
        {
            IsSuccess = false,
            ErrorMessage = eventData.Reason,
            NextCommands = new List<object>
            {
                new NotifyPaymentFailureCommand(saga.OrderId, eventData.Reason, saga.CorrelationId)
            }
        });
    }
}

/// <summary>
/// Result of saga state transition
/// </summary>
public class SagaTransitionResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public List<object> NextCommands { get; set; } = new();
    public List<CompensationAction> CompensationActions { get; set; } = new();
}

// Event and command definitions
public record PaymentInitiatedEvent(Guid CorrelationId, Guid OrderId, Guid MerchantId, decimal Amount, string Currency, string PaymentMethod);
public record OrderValidatedEvent(Guid CorrelationId, Guid OrderId, bool IsValid);
public record PaymentProcessedEvent(Guid CorrelationId, Guid OrderId, Guid PaymentId, string TransactionId);
public record PaymentFailedEvent(Guid CorrelationId, Guid OrderId, string Reason);
public record SettlementCompletedEvent(Guid CorrelationId, Guid PaymentId, Guid SettlementId);

public record ValidateOrderCommand(Guid OrderId, Guid MerchantId, Guid CorrelationId);
public record ProcessPaymentCommand(Guid OrderId, decimal Amount, string Currency, string PaymentMethod, Guid CorrelationId);
public record NotifyPaymentSuccessCommand(Guid OrderId, Guid PaymentId, Guid CorrelationId);
public record NotifyPaymentFailureCommand(Guid OrderId, string Reason, Guid CorrelationId);

/// <summary>
/// Saga timeout handling for automatic cleanup
/// </summary>
public class SagaTimeoutService
{
    private readonly ISagaRepository<PaymentProcessingSaga> _paymentSagaRepository;
    private readonly ISagaRepository<RefundProcessingSaga> _refundSagaRepository;
    private readonly ISagaRepository<SettlementProcessingSaga> _settlementSagaRepository;

    public SagaTimeoutService(
        ISagaRepository<PaymentProcessingSaga> paymentSagaRepository,
        ISagaRepository<RefundProcessingSaga> refundSagaRepository,
        ISagaRepository<SettlementProcessingSaga> settlementSagaRepository)
    {
        _paymentSagaRepository = paymentSagaRepository;
        _refundSagaRepository = refundSagaRepository;
        _settlementSagaRepository = settlementSagaRepository;
    }

    /// <summary>
    /// Clean up expired sagas
    /// </summary>
    public async Task CleanupExpiredSagasAsync(CancellationToken cancellationToken = default)
    {
        var timeout = TimeSpan.FromHours(24); // Configurable timeout

        // Cleanup expired payment sagas
        var expiredPaymentSagas = await _paymentSagaRepository.GetExpiredSagasAsync(timeout, cancellationToken);
        foreach (var saga in expiredPaymentSagas)
        {
            if (saga.State == SagaState.InProgress)
            {
                // Mark as failed and trigger compensation
                saga.UpdateState(SagaState.Failed);
                saga.AddMetadata("TimeoutReason", "Saga exceeded maximum execution time");
                await _paymentSagaRepository.SaveAsync(saga, cancellationToken);
            }
        }

        // Similar cleanup for other saga types...
    }
}
