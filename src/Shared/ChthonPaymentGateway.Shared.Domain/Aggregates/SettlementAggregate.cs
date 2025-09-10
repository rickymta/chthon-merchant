using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.Enums;

namespace ChthonPaymentGateway.Shared.Domain.Aggregates;

// ============================================================================
// SETTLEMENT AGGREGATE ROOT
// ============================================================================
public class SettlementAggregate : BaseEntity, IAggregateRoot
{
    // Properties
    public string SettlementId { get; private set; } = string.Empty;
    public string MerchantId { get; private set; } = string.Empty;
    public SettlementStatus Status { get; private set; }
    public SettlementType Type { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public decimal TotalAmount { get; private set; }
    public decimal FeeAmount { get; private set; }
    public decimal NetAmount { get; private set; }
    public DateTime SettlementDate { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? BankAccountId { get; private set; }
    public string? ExternalTransactionId { get; private set; }
    public string? FailureReason { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    // Navigation properties
    public List<SettlementEntry> Entries { get; private set; } = new();
    public List<Payout> Payouts { get; private set; } = new();

    // Constructor
    private SettlementAggregate() { } // For EF Core

    public SettlementAggregate(
        string merchantId,
        SettlementType type,
        string currency,
        DateTime settlementDate,
        string? bankAccountId = null,
        Dictionary<string, string>? metadata = null)
    {
        SettlementId = GenerateSettlementId();
        MerchantId = merchantId;
        Type = type;
        Currency = currency;
        SettlementDate = settlementDate;
        BankAccountId = bankAccountId;
        Status = SettlementStatus.Pending;
        TotalAmount = 0;
        FeeAmount = 0;
        NetAmount = 0;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    // Methods
    public void UpdateStatus(SettlementStatus status, string? failureReason = null)
    {
        Status = status;
        FailureReason = failureReason;
        
        switch (status)
        {
            case SettlementStatus.Processing:
                ProcessedAt = DateTime.UtcNow;
                break;
            case SettlementStatus.Completed:
                CompletedAt = DateTime.UtcNow;
                break;
        }
        
        UpdatedAt = DateTime.UtcNow;
        AddDomainEvent(new SettlementStatusChangedEvent(Id, status, failureReason));
    }

    public void AddEntry(SettlementEntry entry)
    {
        Entries.Add(entry);
        RecalculateAmounts();
        UpdatedAt = DateTime.UtcNow;
    }

    public void RemoveEntry(Guid entryId)
    {
        var entry = Entries.FirstOrDefault(e => e.Id == entryId);
        if (entry != null)
        {
            Entries.Remove(entry);
            RecalculateAmounts();
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public void SetExternalTransactionId(string externalTransactionId)
    {
        ExternalTransactionId = externalTransactionId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddPayout(Payout payout)
    {
        Payouts.Add(payout);
        UpdatedAt = DateTime.UtcNow;
    }

    private void RecalculateAmounts()
    {
        TotalAmount = Entries.Sum(e => e.Amount);
        FeeAmount = Entries.Sum(e => e.FeeAmount);
        NetAmount = TotalAmount - FeeAmount;
    }

    public bool CanProcess() => Status == SettlementStatus.Pending && Entries.Any();

    private static string GenerateSettlementId() => $"set_{Guid.NewGuid():N}";
}

// ============================================================================
// SETTLEMENT ENTITIES
// ============================================================================
public class SettlementEntry : BaseEntity
{
    public string EntryId { get; private set; } = string.Empty;
    public Guid SettlementId { get; private set; }
    public string TransactionId { get; private set; } = string.Empty;
    public string PaymentId { get; private set; } = string.Empty;
    public TransactionType TransactionType { get; private set; }
    public decimal Amount { get; private set; }
    public decimal FeeAmount { get; private set; }
    public decimal NetAmount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public DateTime TransactionDate { get; private set; }
    public string? Description { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private SettlementEntry() { } // For EF Core

    public SettlementEntry(
        Guid settlementId,
        string transactionId,
        string paymentId,
        TransactionType transactionType,
        decimal amount,
        decimal feeAmount,
        string currency,
        DateTime transactionDate,
        string? description = null,
        Dictionary<string, string>? metadata = null)
    {
        EntryId = GenerateEntryId();
        SettlementId = settlementId;
        TransactionId = transactionId;
        PaymentId = paymentId;
        TransactionType = transactionType;
        Amount = amount;
        FeeAmount = feeAmount;
        NetAmount = amount - feeAmount;
        Currency = currency;
        TransactionDate = transactionDate;
        Description = description;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    private static string GenerateEntryId() => $"sen_{Guid.NewGuid():N}";
}

public class Payout : BaseEntity
{
    public string PayoutId { get; private set; } = string.Empty;
    public Guid SettlementId { get; private set; }
    public string MerchantId { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public PaymentStatus Status { get; private set; }
    public string BankAccountId { get; private set; } = string.Empty;
    public DateTime? ProcessedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? ExternalPayoutId { get; private set; }
    public string? FailureReason { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private Payout() { } // For EF Core

    public Payout(
        Guid settlementId,
        string merchantId,
        decimal amount,
        string currency,
        string bankAccountId,
        Dictionary<string, string>? metadata = null)
    {
        PayoutId = GeneratePayoutId();
        SettlementId = settlementId;
        MerchantId = merchantId;
        Amount = amount;
        Currency = currency;
        BankAccountId = bankAccountId;
        Status = PaymentStatus.Pending;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void UpdateStatus(PaymentStatus status, string? failureReason = null)
    {
        Status = status;
        FailureReason = failureReason;
        
        switch (status)
        {
            case PaymentStatus.Processing:
                ProcessedAt = DateTime.UtcNow;
                break;
            case PaymentStatus.Captured:
                CompletedAt = DateTime.UtcNow;
                break;
        }
        
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetExternalPayoutId(string externalPayoutId)
    {
        ExternalPayoutId = externalPayoutId;
        UpdatedAt = DateTime.UtcNow;
    }

    private static string GeneratePayoutId() => $"po_{Guid.NewGuid():N}";
}

// ============================================================================
// DOMAIN EVENTS
// ============================================================================
public class SettlementStatusChangedEvent : BaseDomainEvent
{
    public Guid SettlementId { get; }
    public SettlementStatus NewStatus { get; }
    public string? FailureReason { get; }

    public SettlementStatusChangedEvent(Guid settlementId, SettlementStatus newStatus, string? failureReason = null)
    {
        SettlementId = settlementId;
        NewStatus = newStatus;
        FailureReason = failureReason;
    }
}
