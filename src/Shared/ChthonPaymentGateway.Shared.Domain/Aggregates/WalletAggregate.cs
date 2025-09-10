using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.Enums;

namespace ChthonPaymentGateway.Shared.Domain.Aggregates;

// ============================================================================
// WALLET AGGREGATE ROOT
// ============================================================================
public class WalletAggregate : BaseEntity, IAggregateRoot
{
    // Properties
    public string WalletId { get; private set; } = string.Empty;
    public string OwnerId { get; private set; } = string.Empty; // Customer or Merchant ID
    public string OwnerType { get; private set; } = string.Empty; // Customer, Merchant, System
    public WalletStatus Status { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public decimal Balance { get; private set; }
    public decimal AvailableBalance { get; private set; }
    public decimal HeldBalance { get; private set; }
    public string? Description { get; private set; }
    public DateTime? SuspendedAt { get; private set; }
    public string? SuspensionReason { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    // Navigation properties
    public List<WalletTransaction> Transactions { get; private set; } = new();
    public List<WalletLimit> Limits { get; private set; } = new();

    // Constructor
    private WalletAggregate() { } // For EF Core

    public WalletAggregate(
        string ownerId,
        string ownerType,
        string currency,
        string? description = null,
        Dictionary<string, string>? metadata = null)
    {
        WalletId = GenerateWalletId();
        OwnerId = ownerId;
        OwnerType = ownerType;
        Currency = currency;
        Status = WalletStatus.Active;
        Balance = 0;
        AvailableBalance = 0;
        HeldBalance = 0;
        Description = description;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    // Methods
    public void UpdateStatus(WalletStatus status, string? reason = null)
    {
        Status = status;
        if (status == WalletStatus.Suspended || status == WalletStatus.Frozen)
        {
            SuspendedAt = DateTime.UtcNow;
            SuspensionReason = reason;
        }
        else
        {
            SuspendedAt = null;
            SuspensionReason = null;
        }
        UpdatedAt = DateTime.UtcNow;
    }

    public void Credit(decimal amount, string reference, string? description = null)
    {
        if (amount <= 0) throw new ArgumentException("Amount must be positive");
        
        Balance += amount;
        AvailableBalance += amount;
        
        var transaction = new WalletTransaction(
            Id,
            WalletTransactionType.Credit,
            amount,
            Currency,
            reference,
            description);
        
        Transactions.Add(transaction);
        UpdatedAt = DateTime.UtcNow;
        
        AddDomainEvent(new WalletBalanceChangedEvent(Id, amount, Balance));
    }

    public void Debit(decimal amount, string reference, string? description = null)
    {
        if (amount <= 0) throw new ArgumentException("Amount must be positive");
        if (AvailableBalance < amount) throw new InvalidOperationException("Insufficient balance");
        
        Balance -= amount;
        AvailableBalance -= amount;
        
        var transaction = new WalletTransaction(
            Id,
            WalletTransactionType.Debit,
            amount,
            Currency,
            reference,
            description);
        
        Transactions.Add(transaction);
        UpdatedAt = DateTime.UtcNow;
        
        AddDomainEvent(new WalletBalanceChangedEvent(Id, -amount, Balance));
    }

    public void Hold(decimal amount, string reference, string? description = null)
    {
        if (amount <= 0) throw new ArgumentException("Amount must be positive");
        if (AvailableBalance < amount) throw new InvalidOperationException("Insufficient available balance");
        
        AvailableBalance -= amount;
        HeldBalance += amount;
        
        var transaction = new WalletTransaction(
            Id,
            WalletTransactionType.Hold,
            amount,
            Currency,
            reference,
            description);
        
        Transactions.Add(transaction);
        UpdatedAt = DateTime.UtcNow;
    }

    public void Release(decimal amount, string reference, string? description = null)
    {
        if (amount <= 0) throw new ArgumentException("Amount must be positive");
        if (HeldBalance < amount) throw new InvalidOperationException("Insufficient held balance");
        
        HeldBalance -= amount;
        AvailableBalance += amount;
        
        var transaction = new WalletTransaction(
            Id,
            WalletTransactionType.Release,
            amount,
            Currency,
            reference,
            description);
        
        Transactions.Add(transaction);
        UpdatedAt = DateTime.UtcNow;
    }

    public void Transfer(WalletAggregate toWallet, decimal amount, string reference, string? description = null)
    {
        if (amount <= 0) throw new ArgumentException("Amount must be positive");
        if (Currency != toWallet.Currency) throw new InvalidOperationException("Currency mismatch");
        
        Debit(amount, reference, $"Transfer to {toWallet.WalletId}: {description}");
        toWallet.Credit(amount, reference, $"Transfer from {WalletId}: {description}");
    }

    public void AddLimit(WalletLimit limit)
    {
        Limits.Add(limit);
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsActive() => Status == WalletStatus.Active;

    private static string GenerateWalletId() => $"wal_{Guid.NewGuid():N}";
}

// ============================================================================
// WALLET ENTITIES
// ============================================================================
public class WalletTransaction : BaseEntity
{
    public string TransactionId { get; private set; } = string.Empty;
    public Guid WalletId { get; private set; }
    public WalletTransactionType Type { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public string Reference { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public string? ExternalTransactionId { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private WalletTransaction() { } // For EF Core

    public WalletTransaction(
        Guid walletId,
        WalletTransactionType type,
        decimal amount,
        string currency,
        string reference,
        string? description = null,
        string? externalTransactionId = null,
        Dictionary<string, string>? metadata = null)
    {
        TransactionId = GenerateTransactionId();
        WalletId = walletId;
        Type = type;
        Amount = amount;
        Currency = currency;
        Reference = reference;
        Description = description;
        ExternalTransactionId = externalTransactionId;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void SetBalanceAfter(decimal balance)
    {
        BalanceAfter = balance;
        UpdatedAt = DateTime.UtcNow;
    }

    private static string GenerateTransactionId() => $"wtx_{Guid.NewGuid():N}";
}

public class WalletLimit : BaseEntity
{
    public Guid WalletId { get; private set; }
    public string LimitType { get; private set; } = string.Empty; // Daily, Monthly, Transaction, etc.
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public DateTime? StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }
    public bool IsActive { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private WalletLimit() { } // For EF Core

    public WalletLimit(
        Guid walletId,
        string limitType,
        decimal amount,
        string currency,
        DateTime? startDate = null,
        DateTime? endDate = null,
        Dictionary<string, string>? metadata = null)
    {
        WalletId = walletId;
        LimitType = limitType;
        Amount = amount;
        Currency = currency;
        StartDate = startDate;
        EndDate = endDate;
        IsActive = true;
        Metadata = metadata ?? new Dictionary<string, string>();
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

    public bool IsValid(DateTime date)
    {
        if (!IsActive) return false;
        if (StartDate.HasValue && date < StartDate.Value) return false;
        if (EndDate.HasValue && date > EndDate.Value) return false;
        return true;
    }
}

// ============================================================================
// DOMAIN EVENTS
// ============================================================================
public class WalletBalanceChangedEvent : BaseDomainEvent
{
    public Guid WalletId { get; }
    public decimal AmountChanged { get; }
    public decimal NewBalance { get; }

    public WalletBalanceChangedEvent(Guid walletId, decimal amountChanged, decimal newBalance)
    {
        WalletId = walletId;
        AmountChanged = amountChanged;
        NewBalance = newBalance;
    }
}
