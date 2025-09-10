using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.Enums;

namespace ChthonPaymentGateway.Shared.Domain.Entities;

// ============================================================================
// LEDGER ENTITIES
// ============================================================================
public class LedgerEntry : BaseEntity
{
    public string EntryId { get; private set; } = string.Empty;
    public Guid AccountId { get; private set; }
    public LedgerEntryType Type { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public string Reference { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DateTime TransactionDate { get; private set; }
    public string? ExternalTransactionId { get; private set; }
    public Guid? RelatedEntryId { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private LedgerEntry() { } // For EF Core

    public LedgerEntry(
        Guid accountId,
        LedgerEntryType type,
        decimal amount,
        string currency,
        string reference,
        string? description = null,
        DateTime? transactionDate = null,
        string? externalTransactionId = null,
        Guid? relatedEntryId = null,
        Dictionary<string, string>? metadata = null)
    {
        EntryId = GenerateEntryId();
        AccountId = accountId;
        Type = type;
        Amount = amount;
        Currency = currency;
        Reference = reference;
        Description = description;
        TransactionDate = transactionDate ?? DateTime.UtcNow;
        ExternalTransactionId = externalTransactionId;
        RelatedEntryId = relatedEntryId;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    private static string GenerateEntryId() => $"led_{Guid.NewGuid():N}";
}

public class Account : BaseEntity
{
    public string AccountNumber { get; private set; } = string.Empty;
    public string AccountName { get; private set; } = string.Empty;
    public AccountType Type { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public decimal Balance { get; private set; }
    public bool IsActive { get; private set; }
    public string? ParentAccountId { get; private set; }
    public string OwnerId { get; private set; } = string.Empty; // Merchant ID, System, etc.
    public string OwnerType { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private Account() { } // For EF Core

    public Account(
        string accountNumber,
        string accountName,
        AccountType type,
        string currency,
        string ownerId,
        string ownerType,
        string? description = null,
        string? parentAccountId = null,
        Dictionary<string, string>? metadata = null)
    {
        AccountNumber = accountNumber;
        AccountName = accountName;
        Type = type;
        Currency = currency;
        OwnerId = ownerId;
        OwnerType = ownerType;
        Description = description;
        ParentAccountId = parentAccountId;
        Balance = 0;
        IsActive = true;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void UpdateBalance(decimal newBalance)
    {
        Balance = newBalance;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }
}

public class FinancialTransaction : BaseEntity
{
    public string TransactionId { get; private set; } = string.Empty;
    public TransactionType Type { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public PaymentStatus Status { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DateTime TransactionDate { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public string? FromAccountId { get; private set; }
    public string? ToAccountId { get; private set; }
    public string? ExternalTransactionId { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private FinancialTransaction() { } // For EF Core

    public FinancialTransaction(
        TransactionType type,
        decimal amount,
        string currency,
        string reference,
        string? description = null,
        string? fromAccountId = null,
        string? toAccountId = null,
        string? externalTransactionId = null,
        Dictionary<string, string>? metadata = null)
    {
        TransactionId = GenerateTransactionId();
        Type = type;
        Amount = amount;
        Currency = currency;
        Reference = reference;
        Description = description;
        FromAccountId = fromAccountId;
        ToAccountId = toAccountId;
        ExternalTransactionId = externalTransactionId;
        Status = PaymentStatus.Pending;
        TransactionDate = DateTime.UtcNow;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void UpdateStatus(PaymentStatus status)
    {
        Status = status;
        if (status == PaymentStatus.Captured || status == PaymentStatus.Failed)
        {
            ProcessedAt = DateTime.UtcNow;
        }
        UpdatedAt = DateTime.UtcNow;
    }

    private static string GenerateTransactionId() => $"ftr_{Guid.NewGuid():N}";
}

// ============================================================================
// AUDIT AND SECURITY ENTITIES
// ============================================================================
public class AuditLog : BaseEntity
{
    public string EventId { get; private set; } = string.Empty;
    public AuditEventType EventType { get; private set; }
    public string EntityType { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public string? UserId { get; private set; }
    public string? UserName { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string? OldValues { get; private set; }
    public string? NewValues { get; private set; }
    public DateTime Timestamp { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private AuditLog() { } // For EF Core

    public AuditLog(
        AuditEventType eventType,
        string entityType,
        string entityId,
        string action,
        string? userId = null,
        string? userName = null,
        string? oldValues = null,
        string? newValues = null,
        string? ipAddress = null,
        string? userAgent = null,
        Dictionary<string, string>? metadata = null)
    {
        EventId = GenerateEventId();
        EventType = eventType;
        EntityType = entityType;
        EntityId = entityId;
        UserId = userId;
        UserName = userName;
        Action = action;
        OldValues = oldValues;
        NewValues = newValues;
        Timestamp = DateTime.UtcNow;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    private static string GenerateEventId() => $"aud_{Guid.NewGuid():N}";
}

public class SecurityEvent : BaseEntity
{
    public string EventId { get; private set; } = string.Empty;
    public SecurityEventType EventType { get; private set; }
    public string? UserId { get; private set; }
    public string? UserName { get; private set; }
    public string? Email { get; private set; }
    public RiskLevel RiskLevel { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public DateTime Timestamp { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public string? Location { get; private set; }
    public bool IsResolved { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public string? ResolvedBy { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private SecurityEvent() { } // For EF Core

    public SecurityEvent(
        SecurityEventType eventType,
        string description,
        RiskLevel riskLevel = RiskLevel.Medium,
        string? userId = null,
        string? userName = null,
        string? email = null,
        string? ipAddress = null,
        string? userAgent = null,
        string? location = null,
        Dictionary<string, string>? metadata = null)
    {
        EventId = GenerateEventId();
        EventType = eventType;
        Description = description;
        RiskLevel = riskLevel;
        UserId = userId;
        UserName = userName;
        Email = email;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        Location = location;
        Timestamp = DateTime.UtcNow;
        IsResolved = false;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void Resolve(string resolvedBy)
    {
        IsResolved = true;
        ResolvedAt = DateTime.UtcNow;
        ResolvedBy = resolvedBy;
        UpdatedAt = DateTime.UtcNow;
    }

    private static string GenerateEventId() => $"sec_{Guid.NewGuid():N}";
}

// ============================================================================
// IDEMPOTENCY ENTITY
// ============================================================================
public class IdempotencyKey : BaseEntity
{
    public string Key { get; private set; } = string.Empty;
    public string RequestHash { get; private set; } = string.Empty;
    public string? ResponseData { get; private set; }
    public int StatusCode { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public bool IsProcessed { get; private set; }

    private IdempotencyKey() { } // For EF Core

    public IdempotencyKey(
        string key,
        string requestHash,
        DateTime? expiresAt = null)
    {
        Key = key;
        RequestHash = requestHash;
        ExpiresAt = expiresAt ?? DateTime.UtcNow.AddHours(24); // Default 24 hours
        IsProcessed = false;
        StatusCode = 0;
    }

    public void SetResponse(string responseData, int statusCode)
    {
        ResponseData = responseData;
        StatusCode = statusCode;
        IsProcessed = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsExpired() => DateTime.UtcNow > ExpiresAt;
}
