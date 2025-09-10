using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.Enums;

namespace ChthonPaymentGateway.Shared.Domain.Entities;

// ============================================================================
// PAYMENT SESSION ENTITY
// ============================================================================
public class PaymentSession : BaseEntity
{
    // Properties
    public string SessionId { get; private set; } = string.Empty;
    public Guid OrderId { get; private set; }
    public string MerchantId { get; private set; } = string.Empty;
    public PaymentStatus Status { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string? CustomerEmail { get; private set; }
    public string? ProviderSessionId { get; private set; }
    public string? ProviderTransactionId { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public DateTime? AuthorizedAt { get; private set; }
    public DateTime? CapturedAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public string? FailureReason { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();
    public PaymentMethodDetails? PaymentMethodDetails { get; private set; }

    // Constructor
    private PaymentSession() { } // For EF Core

    public PaymentSession(
        Guid orderId,
        string merchantId,
        PaymentMethod paymentMethod,
        decimal amount,
        string currency,
        string? description = null,
        string? customerEmail = null,
        Dictionary<string, string>? metadata = null)
    {
        SessionId = GenerateSessionId();
        OrderId = orderId;
        MerchantId = merchantId;
        PaymentMethod = paymentMethod;
        Amount = amount;
        Currency = currency;
        Description = description;
        CustomerEmail = customerEmail;
        Status = PaymentStatus.Pending;
        ExpiresAt = DateTime.UtcNow.AddMinutes(15); // Default 15 minutes
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    // Methods
    public void UpdateStatus(PaymentStatus status, string? failureReason = null)
    {
        Status = status;
        FailureReason = failureReason;
        UpdatedAt = DateTime.UtcNow;

        switch (status)
        {
            case PaymentStatus.Authorized:
                AuthorizedAt = DateTime.UtcNow;
                break;
            case PaymentStatus.Captured:
                CapturedAt = DateTime.UtcNow;
                break;
            case PaymentStatus.Cancelled:
            case PaymentStatus.Failed:
                CancelledAt = DateTime.UtcNow;
                break;
        }
        
        // Add domain event
        AddDomainEvent(new PaymentSessionStatusChangedEvent(Id, status, failureReason));
    }

    public void SetProviderDetails(string providerSessionId, string? providerTransactionId = null)
    {
        ProviderSessionId = providerSessionId;
        ProviderTransactionId = providerTransactionId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetPaymentMethodDetails(PaymentMethodDetails details)
    {
        PaymentMethodDetails = details;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ExtendExpiry(int minutes)
    {
        ExpiresAt = DateTime.UtcNow.AddMinutes(minutes);
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsExpired() => ExpiresAt.HasValue && ExpiresAt.Value < DateTime.UtcNow;

    private static string GenerateSessionId() => $"sess_{Guid.NewGuid():N}";
}

// ============================================================================
// PAYMENT METHOD DETAILS
// ============================================================================
public class PaymentMethodDetails
{
    public string Type { get; set; } = string.Empty;
    public CardDetails? Card { get; set; }
    public BankAccountDetails? BankAccount { get; set; }
    public WalletDetails? Wallet { get; set; }
    public Dictionary<string, string> AdditionalData { get; set; } = new();
}

public class CardDetails
{
    public string Last4 { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public int ExpiryMonth { get; set; }
    public int ExpiryYear { get; set; }
    public string? Fingerprint { get; set; }
    public string? Country { get; set; }
    public bool? IsDebit { get; set; }
}

public class BankAccountDetails
{
    public string AccountType { get; set; } = string.Empty;
    public string Last4 { get; set; } = string.Empty;
    public string? BankName { get; set; }
    public string? Country { get; set; }
}

public class WalletDetails
{
    public string WalletType { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
}

// ============================================================================
// DOMAIN EVENTS
// ============================================================================
public class PaymentSessionStatusChangedEvent : BaseDomainEvent
{
    public Guid PaymentSessionId { get; }
    public PaymentStatus NewStatus { get; }
    public string? FailureReason { get; }

    public PaymentSessionStatusChangedEvent(Guid paymentSessionId, PaymentStatus newStatus, string? failureReason = null)
    {
        PaymentSessionId = paymentSessionId;
        NewStatus = newStatus;
        FailureReason = failureReason;
    }
}
