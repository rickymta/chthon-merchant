using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.Enums;

namespace ChthonPaymentGateway.Shared.Domain.Aggregates;

// ============================================================================
// PAYMENT AGGREGATE ROOT
// ============================================================================
public class PaymentAggregate : BaseEntity, IAggregateRoot
{
    // Properties
    public string PaymentId { get; private set; } = string.Empty;
    public Guid OrderId { get; private set; }
    public string MerchantId { get; private set; } = string.Empty;
    public PaymentStatus Status { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public TransactionType TransactionType { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public decimal ProcessingFee { get; private set; }
    public string? Description { get; private set; }
    public string? CustomerEmail { get; private set; }
    public string? ProviderTransactionId { get; private set; }
    public string? AuthorizationCode { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public DateTime? SettledAt { get; private set; }
    public string? FailureReason { get; private set; }
    public RiskLevel RiskLevel { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    // Navigation properties
    public List<PaymentTransaction> Transactions { get; private set; } = new();
    public List<PaymentAuthorization> Authorizations { get; private set; } = new();
    public List<PaymentCapture> Captures { get; private set; } = new();
    public List<PaymentRefund> Refunds { get; private set; } = new();

    // Constructor
    private PaymentAggregate() { } // For EF Core

    public PaymentAggregate(
        Guid orderId,
        string merchantId,
        PaymentMethod paymentMethod,
        TransactionType transactionType,
        decimal amount,
        string currency,
        string? description = null,
        string? customerEmail = null,
        Dictionary<string, string>? metadata = null)
    {
        PaymentId = GeneratePaymentId();
        OrderId = orderId;
        MerchantId = merchantId;
        PaymentMethod = paymentMethod;
        TransactionType = transactionType;
        Amount = amount;
        Currency = currency;
        Description = description;
        CustomerEmail = customerEmail;
        Status = PaymentStatus.Pending;
        RiskLevel = RiskLevel.Low;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    // Methods
    public void UpdateStatus(PaymentStatus status, string? failureReason = null)
    {
        Status = status;
        FailureReason = failureReason;
        
        if (status == PaymentStatus.Captured || status == PaymentStatus.Failed)
        {
            ProcessedAt = DateTime.UtcNow;
        }
        
        UpdatedAt = DateTime.UtcNow;
        AddDomainEvent(new PaymentStatusChangedEvent(Id, status, failureReason));
    }

    public void SetAuthorizationCode(string authorizationCode)
    {
        AuthorizationCode = authorizationCode;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetProviderTransactionId(string providerTransactionId)
    {
        ProviderTransactionId = providerTransactionId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetRiskLevel(RiskLevel riskLevel)
    {
        RiskLevel = riskLevel;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddTransaction(PaymentTransaction transaction)
    {
        Transactions.Add(transaction);
        UpdatedAt = DateTime.UtcNow;
    }

    public decimal GetRefundedAmount() => Refunds.Where(r => r.Status == PaymentStatus.Captured).Sum(r => r.Amount);

    public decimal GetAvailableRefundAmount() => Amount - GetRefundedAmount();

    public bool CanRefund(decimal amount) => GetAvailableRefundAmount() >= amount;

    private static string GeneratePaymentId() => $"pay_{Guid.NewGuid():N}";
}

// ============================================================================
// PAYMENT ENTITIES
// ============================================================================
public class PaymentTransaction : BaseEntity
{
    public string TransactionId { get; private set; } = string.Empty;
    public Guid PaymentId { get; private set; }
    public TransactionType Type { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public PaymentStatus Status { get; private set; }
    public string? ProviderTransactionId { get; private set; }
    public string? AuthorizationCode { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public string? FailureReason { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private PaymentTransaction() { } // For EF Core

    public PaymentTransaction(
        Guid paymentId,
        TransactionType type,
        decimal amount,
        string currency,
        Dictionary<string, string>? metadata = null)
    {
        TransactionId = GenerateTransactionId();
        PaymentId = paymentId;
        Type = type;
        Amount = amount;
        Currency = currency;
        Status = PaymentStatus.Pending;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void UpdateStatus(PaymentStatus status, string? failureReason = null)
    {
        Status = status;
        FailureReason = failureReason;
        if (status == PaymentStatus.Captured || status == PaymentStatus.Failed)
        {
            ProcessedAt = DateTime.UtcNow;
        }
        UpdatedAt = DateTime.UtcNow;
    }

    private static string GenerateTransactionId() => $"txn_{Guid.NewGuid():N}";
}

public class PaymentAuthorization : BaseEntity
{
    public string AuthorizationId { get; private set; } = string.Empty;
    public Guid PaymentId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public string AuthorizationCode { get; private set; } = string.Empty;
    public PaymentStatus Status { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public string? ProviderAuthId { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private PaymentAuthorization() { } // For EF Core

    public PaymentAuthorization(
        Guid paymentId,
        decimal amount,
        string currency,
        string authorizationCode,
        DateTime? expiresAt = null,
        Dictionary<string, string>? metadata = null)
    {
        AuthorizationId = GenerateAuthorizationId();
        PaymentId = paymentId;
        Amount = amount;
        Currency = currency;
        AuthorizationCode = authorizationCode;
        Status = PaymentStatus.Authorized;
        ExpiresAt = expiresAt ?? DateTime.UtcNow.AddDays(7); // Default 7 days
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public bool IsExpired() => ExpiresAt.HasValue && ExpiresAt.Value < DateTime.UtcNow;

    private static string GenerateAuthorizationId() => $"auth_{Guid.NewGuid():N}";
}

public class PaymentCapture : BaseEntity
{
    public string CaptureId { get; private set; } = string.Empty;
    public Guid PaymentId { get; private set; }
    public Guid? AuthorizationId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public PaymentStatus Status { get; private set; }
    public DateTime? CapturedAt { get; private set; }
    public string? ProviderCaptureId { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private PaymentCapture() { } // For EF Core

    public PaymentCapture(
        Guid paymentId,
        decimal amount,
        string currency,
        Guid? authorizationId = null,
        Dictionary<string, string>? metadata = null)
    {
        CaptureId = GenerateCaptureId();
        PaymentId = paymentId;
        AuthorizationId = authorizationId;
        Amount = amount;
        Currency = currency;
        Status = PaymentStatus.Pending;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void MarkAsCaptured(DateTime? capturedAt = null)
    {
        Status = PaymentStatus.Captured;
        CapturedAt = capturedAt ?? DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    private static string GenerateCaptureId() => $"capt_{Guid.NewGuid():N}";
}

public class PaymentRefund : BaseEntity
{
    public string RefundId { get; private set; } = string.Empty;
    public Guid PaymentId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public PaymentStatus Status { get; private set; }
    public string? Reason { get; private set; }
    public DateTime? RefundedAt { get; private set; }
    public string? ProviderRefundId { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private PaymentRefund() { } // For EF Core

    public PaymentRefund(
        Guid paymentId,
        decimal amount,
        string currency,
        string? reason = null,
        Dictionary<string, string>? metadata = null)
    {
        RefundId = GenerateRefundId();
        PaymentId = paymentId;
        Amount = amount;
        Currency = currency;
        Reason = reason;
        Status = PaymentStatus.Pending;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void MarkAsRefunded(DateTime? refundedAt = null)
    {
        Status = PaymentStatus.Refunded;
        RefundedAt = refundedAt ?? DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    private static string GenerateRefundId() => $"ref_{Guid.NewGuid():N}";
}

public class CardToken : BaseEntity
{
    public string TokenId { get; private set; } = string.Empty;
    public string MerchantId { get; private set; } = string.Empty;
    public string CustomerId { get; private set; } = string.Empty;
    public string Last4 { get; private set; } = string.Empty;
    public string Brand { get; private set; } = string.Empty;
    public int ExpiryMonth { get; private set; }
    public int ExpiryYear { get; private set; }
    public string Fingerprint { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private CardToken() { } // For EF Core

    public CardToken(
        string merchantId,
        string customerId,
        string last4,
        string brand,
        int expiryMonth,
        int expiryYear,
        string fingerprint,
        Dictionary<string, string>? metadata = null)
    {
        TokenId = GenerateTokenId();
        MerchantId = merchantId;
        CustomerId = customerId;
        Last4 = last4;
        Brand = brand;
        ExpiryMonth = expiryMonth;
        ExpiryYear = expiryYear;
        Fingerprint = fingerprint;
        IsActive = true;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsExpired()
    {
        var now = DateTime.UtcNow;
        return new DateTime(ExpiryYear, ExpiryMonth, 1).AddMonths(1) < now;
    }

    private static string GenerateTokenId() => $"tok_{Guid.NewGuid():N}";
}

// ============================================================================
// DOMAIN EVENTS
// ============================================================================
public class PaymentStatusChangedEvent : BaseDomainEvent
{
    public Guid PaymentId { get; }
    public PaymentStatus NewStatus { get; }
    public string? FailureReason { get; }

    public PaymentStatusChangedEvent(Guid paymentId, PaymentStatus newStatus, string? failureReason = null)
    {
        PaymentId = paymentId;
        NewStatus = newStatus;
        FailureReason = failureReason;
    }
}
