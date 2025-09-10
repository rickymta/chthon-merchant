using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.Enums;

namespace ChthonPaymentGateway.Shared.Domain.Aggregates;

// ============================================================================
// DISPUTE AGGREGATE ROOT
// ============================================================================
public class DisputeAggregate : BaseEntity, IAggregateRoot
{
    // Properties
    public string DisputeId { get; private set; } = string.Empty;
    public string PaymentId { get; private set; } = string.Empty;
    public string MerchantId { get; private set; } = string.Empty;
    public DisputeStatus Status { get; private set; }
    public DisputeReason Reason { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public DateTime DisputeDate { get; private set; }
    public DateTime? ResponseDeadline { get; private set; }
    public string? CustomerReason { get; private set; }
    public string? MerchantResponse { get; private set; }
    public DateTime? RespondedAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public string? ResolutionReason { get; private set; }
    public string? ExternalDisputeId { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    // Navigation properties
    public List<ChargebackEvent> ChargebackEvents { get; private set; } = new();
    public List<EvidenceKit> EvidenceKits { get; private set; } = new();

    // Constructor
    private DisputeAggregate() { } // For EF Core

    public DisputeAggregate(
        string paymentId,
        string merchantId,
        DisputeReason reason,
        decimal amount,
        string currency,
        DateTime disputeDate,
        string? customerReason = null,
        string? externalDisputeId = null,
        Dictionary<string, string>? metadata = null)
    {
        DisputeId = GenerateDisputeId();
        PaymentId = paymentId;
        MerchantId = merchantId;
        Reason = reason;
        Amount = amount;
        Currency = currency;
        DisputeDate = disputeDate;
        CustomerReason = customerReason;
        ExternalDisputeId = externalDisputeId;
        Status = DisputeStatus.Open;
        ResponseDeadline = disputeDate.AddDays(14); // Default 14 days to respond
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    // Methods
    public void UpdateStatus(DisputeStatus status, string? resolutionReason = null)
    {
        Status = status;
        ResolutionReason = resolutionReason;
        
        if (status == DisputeStatus.Won || status == DisputeStatus.Lost || 
            status == DisputeStatus.ChargedBack || status == DisputeStatus.WarningClosed)
        {
            ResolvedAt = DateTime.UtcNow;
        }
        
        UpdatedAt = DateTime.UtcNow;
        AddDomainEvent(new DisputeStatusChangedEvent(Id, status, resolutionReason));
    }

    public void AddMerchantResponse(string response)
    {
        MerchantResponse = response;
        RespondedAt = DateTime.UtcNow;
        
        if (Status == DisputeStatus.Open)
        {
            UpdateStatus(DisputeStatus.UnderReview);
        }
        
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddChargebackEvent(ChargebackEvent chargebackEvent)
    {
        ChargebackEvents.Add(chargebackEvent);
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddEvidenceKit(EvidenceKit evidenceKit)
    {
        EvidenceKits.Add(evidenceKit);
        UpdatedAt = DateTime.UtcNow;
    }

    public void ExtendDeadline(DateTime newDeadline)
    {
        ResponseDeadline = newDeadline;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsResponseOverdue() => ResponseDeadline.HasValue && ResponseDeadline.Value < DateTime.UtcNow && Status == DisputeStatus.Open;

    public bool CanRespond() => Status == DisputeStatus.Open || Status == DisputeStatus.NeedsResponse;

    private static string GenerateDisputeId() => $"dis_{Guid.NewGuid():N}";
}

// ============================================================================
// DISPUTE ENTITIES
// ============================================================================
public class ChargebackEvent : BaseEntity
{
    public string EventId { get; private set; } = string.Empty;
    public Guid DisputeId { get; private set; }
    public string EventType { get; private set; } = string.Empty; // Chargeback, PreArbitration, Arbitration, etc.
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public DateTime EventDate { get; private set; }
    public string? ReasonCode { get; private set; }
    public string? Description { get; private set; }
    public string? ExternalEventId { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private ChargebackEvent() { } // For EF Core

    public ChargebackEvent(
        Guid disputeId,
        string eventType,
        decimal amount,
        string currency,
        DateTime eventDate,
        string? reasonCode = null,
        string? description = null,
        string? externalEventId = null,
        Dictionary<string, string>? metadata = null)
    {
        EventId = GenerateEventId();
        DisputeId = disputeId;
        EventType = eventType;
        Amount = amount;
        Currency = currency;
        EventDate = eventDate;
        ReasonCode = reasonCode;
        Description = description;
        ExternalEventId = externalEventId;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    private static string GenerateEventId() => $"cbev_{Guid.NewGuid():N}";
}

public class EvidenceKit : BaseEntity
{
    public string KitId { get; private set; } = string.Empty;
    public Guid DisputeId { get; private set; }
    public string EvidenceType { get; private set; } = string.Empty; // Receipt, Proof of Delivery, etc.
    public string FileName { get; private set; } = string.Empty;
    public string? FileUrl { get; private set; }
    public long FileSize { get; private set; }
    public string? Description { get; private set; }
    public DateTime UploadedAt { get; private set; }
    public string UploadedBy { get; private set; } = string.Empty;
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private EvidenceKit() { } // For EF Core

    public EvidenceKit(
        Guid disputeId,
        string evidenceType,
        string fileName,
        string? fileUrl,
        long fileSize,
        string uploadedBy,
        string? description = null,
        Dictionary<string, string>? metadata = null)
    {
        KitId = GenerateKitId();
        DisputeId = disputeId;
        EvidenceType = evidenceType;
        FileName = fileName;
        FileUrl = fileUrl;
        FileSize = fileSize;
        UploadedBy = uploadedBy;
        Description = description;
        UploadedAt = DateTime.UtcNow;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void UpdateFileUrl(string fileUrl)
    {
        FileUrl = fileUrl;
        UpdatedAt = DateTime.UtcNow;
    }

    private static string GenerateKitId() => $"evk_{Guid.NewGuid():N}";
}

// ============================================================================
// DOMAIN EVENTS
// ============================================================================
public class DisputeStatusChangedEvent : BaseDomainEvent
{
    public Guid DisputeId { get; }
    public DisputeStatus NewStatus { get; }
    public string? ResolutionReason { get; }

    public DisputeStatusChangedEvent(Guid disputeId, DisputeStatus newStatus, string? resolutionReason = null)
    {
        DisputeId = disputeId;
        NewStatus = newStatus;
        ResolutionReason = resolutionReason;
    }
}
