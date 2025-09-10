using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.Enums;
using ChthonPaymentGateway.Shared.Domain.Entities;

namespace ChthonPaymentGateway.Shared.Domain.Aggregates;

// ============================================================================
// MERCHANT AGGREGATE ROOT
// ============================================================================
public class MerchantAggregate : BaseEntity, IAggregateRoot
{
    // Properties
    public string MerchantId { get; private set; } = string.Empty;
    public string BusinessName { get; private set; } = string.Empty;
    public string LegalName { get; private set; } = string.Empty;
    public MerchantType Type { get; private set; }
    public MerchantStatus Status { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Website { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string Country { get; private set; } = string.Empty;
    public string Currency { get; private set; } = string.Empty;
    public string TimeZone { get; private set; } = string.Empty;
    public MerchantAddress BusinessAddress { get; private set; } = null!;
    public DateTime? ActivatedAt { get; private set; }
    public DateTime? SuspendedAt { get; private set; }
    public string? SuspensionReason { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    // Navigation properties
    public List<MerchantContract> Contracts { get; private set; } = new();
    public List<PaymentMethodEntity> SupportedPaymentMethods { get; private set; } = new();
    public MerchantConfiguration Configuration { get; private set; } = null!;
    public List<Webhook> Webhooks { get; private set; } = new();

    // Constructor
    private MerchantAggregate() { } // For EF Core

    public MerchantAggregate(
        string businessName,
        string legalName,
        MerchantType type,
        string email,
        string phone,
        string website,
        string country,
        string currency,
        string timeZone,
        MerchantAddress businessAddress,
        string? description = null,
        Dictionary<string, string>? metadata = null)
    {
        MerchantId = GenerateMerchantId();
        BusinessName = businessName;
        LegalName = legalName;
        Type = type;
        Email = email;
        Phone = phone;
        Website = website;
        Country = country;
        Currency = currency;
        TimeZone = timeZone;
        BusinessAddress = businessAddress;
        Description = description;
        Status = MerchantStatus.Pending;
        Metadata = metadata ?? new Dictionary<string, string>();
        
        // Initialize default configuration
        Configuration = new MerchantConfiguration(Id);
    }

    // Methods
    public void UpdateStatus(MerchantStatus status, string? reason = null)
    {
        var previousStatus = Status;
        Status = status;
        
        switch (status)
        {
            case MerchantStatus.Active:
                ActivatedAt = DateTime.UtcNow;
                SuspendedAt = null;
                SuspensionReason = null;
                break;
            case MerchantStatus.Suspended:
                SuspendedAt = DateTime.UtcNow;
                SuspensionReason = reason;
                break;
        }
        
        UpdatedAt = DateTime.UtcNow;
        AddDomainEvent(new MerchantStatusChangedEvent(Id, previousStatus, status, reason));
    }

    public void UpdateBusinessInfo(string businessName, string legalName, string? description = null)
    {
        BusinessName = businessName;
        LegalName = legalName;
        Description = description;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateContactInfo(string email, string phone, string website)
    {
        Email = email;
        Phone = phone;
        Website = website;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateBusinessAddress(MerchantAddress address)
    {
        BusinessAddress = address;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddPaymentMethod(PaymentMethodEntity paymentMethod)
    {
        if (!SupportedPaymentMethods.Any(pm => pm.Type == paymentMethod.Type))
        {
            SupportedPaymentMethods.Add(paymentMethod);
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public void RemovePaymentMethod(PaymentMethod paymentMethodType)
    {
        var method = SupportedPaymentMethods.FirstOrDefault(pm => pm.Type == paymentMethodType);
        if (method != null)
        {
            SupportedPaymentMethods.Remove(method);
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public void AddWebhook(Webhook webhook)
    {
        Webhooks.Add(webhook);
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsActive() => Status == MerchantStatus.Active;

    private static string GenerateMerchantId() => $"mer_{Guid.NewGuid():N}";
}

// ============================================================================
// MERCHANT ENTITIES
// ============================================================================
public class MerchantContract : BaseEntity
{
    public string ContractId { get; private set; } = string.Empty;
    public Guid MerchantId { get; private set; }
    public string ContractType { get; private set; } = string.Empty;
    public decimal ProcessingFeeRate { get; private set; }
    public decimal FixedFee { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public DateTime EffectiveDate { get; private set; }
    public DateTime? ExpiryDate { get; private set; }
    public bool IsActive { get; private set; }
    public string? Terms { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private MerchantContract() { } // For EF Core

    public MerchantContract(
        Guid merchantId,
        string contractType,
        decimal processingFeeRate,
        decimal fixedFee,
        string currency,
        DateTime effectiveDate,
        DateTime? expiryDate = null,
        string? terms = null,
        Dictionary<string, string>? metadata = null)
    {
        ContractId = GenerateContractId();
        MerchantId = merchantId;
        ContractType = contractType;
        ProcessingFeeRate = processingFeeRate;
        FixedFee = fixedFee;
        Currency = currency;
        EffectiveDate = effectiveDate;
        ExpiryDate = expiryDate;
        IsActive = true;
        Terms = terms;
        Metadata = metadata ?? new Dictionary<string, string>();
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsExpired() => ExpiryDate.HasValue && ExpiryDate.Value < DateTime.UtcNow;

    private static string GenerateContractId() => $"con_{Guid.NewGuid():N}";
}

public class MerchantConfiguration : BaseEntity
{
    public Guid MerchantId { get; private set; }
    public string DefaultCurrency { get; set; } = string.Empty;
    public string TimeZone { get; set; } = string.Empty;
    public int SessionTimeout { get; set; } = 30; // minutes
    public bool AllowPartialCapture { get; set; } = true;
    public bool AllowPartialRefund { get; set; } = true;
    public bool RequireCustomerVerification { get; set; } = false;
    public int MaxRefundDays { get; set; } = 180;
    public decimal DailyTransactionLimit { get; set; } = 100000;
    public decimal MonthlyTransactionLimit { get; set; } = 1000000;
    public RiskLevel DefaultRiskLevel { get; set; } = RiskLevel.Medium;
    public bool EnableFraudDetection { get; set; } = true;
    public Dictionary<string, string> WebhookSettings { get; set; } = new();
    public Dictionary<string, string> NotificationSettings { get; set; } = new();
    public Dictionary<string, string> CustomSettings { get; set; } = new();

    private MerchantConfiguration() { } // For EF Core

    public MerchantConfiguration(Guid merchantId)
    {
        MerchantId = merchantId;
    }

    public void UpdateLimits(decimal dailyLimit, decimal monthlyLimit)
    {
        DailyTransactionLimit = dailyLimit;
        MonthlyTransactionLimit = monthlyLimit;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateRiskSettings(RiskLevel defaultRiskLevel, bool enableFraudDetection)
    {
        DefaultRiskLevel = defaultRiskLevel;
        EnableFraudDetection = enableFraudDetection;
        UpdatedAt = DateTime.UtcNow;
    }
}

public class Webhook : BaseEntity
{
    public string WebhookId { get; private set; } = string.Empty;
    public Guid MerchantId { get; private set; }
    public string Url { get; private set; } = string.Empty;
    public List<string> Events { get; private set; } = new();
    public bool IsActive { get; private set; }
    public string? Secret { get; private set; }
    public int TimeoutSeconds { get; private set; } = 30;
    public int RetryAttempts { get; private set; } = 3;
    public Dictionary<string, string> Headers { get; private set; } = new();
    public DateTime? LastSuccessAt { get; private set; }
    public DateTime? LastFailureAt { get; private set; }
    public string? LastError { get; private set; }

    private Webhook() { } // For EF Core

    public Webhook(
        Guid merchantId,
        string url,
        List<string> events,
        string? secret = null,
        int timeoutSeconds = 30,
        int retryAttempts = 3,
        Dictionary<string, string>? headers = null)
    {
        WebhookId = GenerateWebhookId();
        MerchantId = merchantId;
        Url = url;
        Events = events;
        Secret = secret;
        TimeoutSeconds = timeoutSeconds;
        RetryAttempts = retryAttempts;
        Headers = headers ?? new Dictionary<string, string>();
        IsActive = true;
    }

    public void UpdateUrl(string url)
    {
        Url = url;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateEvents(List<string> events)
    {
        Events = events;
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

    public void RecordSuccess()
    {
        LastSuccessAt = DateTime.UtcNow;
        LastError = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void RecordFailure(string error)
    {
        LastFailureAt = DateTime.UtcNow;
        LastError = error;
        UpdatedAt = DateTime.UtcNow;
    }

    private static string GenerateWebhookId() => $"wh_{Guid.NewGuid():N}";
}

// ============================================================================
// VALUE OBJECTS
// ============================================================================
public class MerchantAddress
{
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
}

// ============================================================================
// DOMAIN EVENTS
// ============================================================================
public class MerchantStatusChangedEvent : BaseDomainEvent
{
    public Guid MerchantId { get; }
    public MerchantStatus PreviousStatus { get; }
    public MerchantStatus NewStatus { get; }
    public string? Reason { get; }

    public MerchantStatusChangedEvent(Guid merchantId, MerchantStatus previousStatus, MerchantStatus newStatus, string? reason = null)
    {
        MerchantId = merchantId;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        Reason = reason;
    }
}
