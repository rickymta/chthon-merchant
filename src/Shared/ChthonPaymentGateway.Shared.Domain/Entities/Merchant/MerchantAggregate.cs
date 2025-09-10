using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.ValueObjects;
using ChthonPaymentGateway.Shared.Domain.Events.Merchant;

namespace ChthonPaymentGateway.Shared.Domain.Entities.Merchant;

/// <summary>
/// Merchant Aggregate Root
/// Represents a merchant that can accept payments through the gateway
/// </summary>
public class MerchantAggregate : AuditableEntity<MerchantId>, IAggregateRoot
{
    private readonly List<PaymentMethod> _paymentMethods = new();
    private readonly List<Webhook> _webhooks = new();
    private readonly List<MerchantContract> _contracts = new();

    public BusinessName BusinessName { get; private set; } = null!;
    public Email ContactEmail { get; private set; } = null!;
    public PhoneNumber? ContactPhone { get; private set; }
    public Address BusinessAddress { get; private set; } = null!;
    public MerchantStatus Status { get; private set; }
    public Currency DefaultCurrency { get; private set; } = null!;
    public string Country { get; private set; } = string.Empty;
    public string Industry { get; private set; } = string.Empty;
    public string MCC { get; private set; } = string.Empty; // Merchant Category Code
    public RiskProfile RiskProfile { get; private set; } = null!;
    public DateTime OnboardedAt { get; private set; }
    public DateTime? ActivatedAt { get; private set; }
    public DateTime? SuspendedAt { get; private set; }
    public string? SuspensionReason { get; private set; }

    // Navigation properties
    public IReadOnlyList<PaymentMethod> PaymentMethods => _paymentMethods.AsReadOnly();
    public IReadOnlyList<Webhook> Webhooks => _webhooks.AsReadOnly();
    public IReadOnlyList<MerchantContract> Contracts => _contracts.AsReadOnly();

    private MerchantAggregate() : base() { } // EF Constructor

    public MerchantAggregate(
        MerchantId id,
        BusinessName businessName,
        Email contactEmail,
        Address businessAddress,
        Currency defaultCurrency,
        string country,
        string industry,
        string mcc) : base(id)
    {
        BusinessName = businessName ?? throw new ArgumentNullException(nameof(businessName));
        ContactEmail = contactEmail ?? throw new ArgumentNullException(nameof(contactEmail));
        BusinessAddress = businessAddress ?? throw new ArgumentNullException(nameof(businessAddress));
        DefaultCurrency = defaultCurrency ?? throw new ArgumentNullException(nameof(defaultCurrency));
        Country = country ?? throw new ArgumentNullException(nameof(country));
        Industry = industry ?? throw new ArgumentNullException(nameof(industry));
        MCC = mcc ?? throw new ArgumentNullException(nameof(mcc));
        
        Status = MerchantStatus.Pending;
        RiskProfile = RiskProfile.CreateDefault();
        OnboardedAt = DateTime.UtcNow;

        AddDomainEvent(new MerchantRegisteredEvent(Id, BusinessName.Value, ContactEmail.Value));
    }

    public void UpdateContactInformation(Email email, PhoneNumber? phone)
    {
        ContactEmail = email ?? throw new ArgumentNullException(nameof(email));
        ContactPhone = phone;
        
        AddDomainEvent(new MerchantContactUpdatedEvent(Id, email.Value, phone?.Value));
    }

    public void UpdateBusinessAddress(Address address)
    {
        BusinessAddress = address ?? throw new ArgumentNullException(nameof(address));
        
        AddDomainEvent(new MerchantAddressUpdatedEvent(Id, address.ToString()));
    }

    public void Activate(string activatedBy)
    {
        if (Status != MerchantStatus.Pending)
            throw new InvalidOperationException($"Cannot activate merchant in {Status} status");

        Status = MerchantStatus.Active;
        ActivatedAt = DateTime.UtcNow;
        
        AddDomainEvent(new MerchantActivatedEvent(Id, activatedBy));
    }

    public void Suspend(string reason, string suspendedBy)
    {
        if (Status != MerchantStatus.Active)
            throw new InvalidOperationException($"Cannot suspend merchant in {Status} status");

        Status = MerchantStatus.Suspended;
        SuspendedAt = DateTime.UtcNow;
        SuspensionReason = reason;
        
        AddDomainEvent(new MerchantSuspendedEvent(Id, reason, suspendedBy));
    }

    public void Deactivate(string reason, string deactivatedBy)
    {
        Status = MerchantStatus.Inactive;
        SuspensionReason = reason;
        
        AddDomainEvent(new MerchantDeactivatedEvent(Id, reason, deactivatedBy));
    }

    public void AddPaymentMethod(PaymentMethod paymentMethod)
    {
        if (paymentMethod == null)
            throw new ArgumentNullException(nameof(paymentMethod));

        if (_paymentMethods.Any(pm => pm.Type == paymentMethod.Type))
            throw new InvalidOperationException($"Payment method {paymentMethod.Type} already exists");

        _paymentMethods.Add(paymentMethod);
        
        AddDomainEvent(new PaymentMethodAddedEvent(Id, paymentMethod.Type.ToString(), paymentMethod.Enabled));
    }

    public void UpdatePaymentMethod(PaymentMethodType type, bool enabled, Money? fee = null)
    {
        var paymentMethod = _paymentMethods.FirstOrDefault(pm => pm.Type == type);
        if (paymentMethod == null)
            throw new InvalidOperationException($"Payment method {type} not found");

        paymentMethod.UpdateStatus(enabled);
        if (fee != null)
            paymentMethod.UpdateFee(fee);
        
        AddDomainEvent(new PaymentMethodUpdatedEvent(Id, type.ToString(), enabled, fee?.Amount));
    }

    public void AddWebhook(Webhook webhook)
    {
        if (webhook == null)
            throw new ArgumentNullException(nameof(webhook));

        _webhooks.Add(webhook);
        
        AddDomainEvent(new WebhookAddedEvent(Id, webhook.Url.Value, webhook.Events.Count));
    }

    public void UpdateRiskProfile(RiskLevel riskLevel, decimal riskScore)
    {
        RiskProfile = new RiskProfile(riskLevel, riskScore, DateTime.UtcNow);
        
        AddDomainEvent(new MerchantRiskUpdatedEvent(Id, riskLevel.ToString(), riskScore));
    }

    public void AddContract(MerchantContract contract)
    {
        if (contract == null)
            throw new ArgumentNullException(nameof(contract));

        _contracts.Add(contract);
        
        AddDomainEvent(new MerchantContractAddedEvent(Id, contract.Id.Value, contract.Type.ToString()));
    }

    public bool CanProcessPayments()
    {
        return Status == MerchantStatus.Active && 
               _paymentMethods.Any(pm => pm.Enabled) &&
               RiskProfile.Level != RiskLevel.Blocked;
    }
}

/// <summary>
/// Merchant ID value object
/// </summary>
public sealed class MerchantId : ValueObject
{
    public string Value { get; }

    public MerchantId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Merchant ID cannot be empty", nameof(value));

        Value = value;
    }

    public static MerchantId NewId() => new($"mch_{Guid.NewGuid():N}");

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    public static implicit operator string(MerchantId merchantId) => merchantId.Value;
    public static explicit operator MerchantId(string value) => new(value);
}

/// <summary>
/// Business name value object
/// </summary>
public sealed class BusinessName : ValueObject
{
    public string Value { get; }

    public BusinessName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Business name cannot be empty", nameof(value));

        if (value.Length > 200)
            throw new ArgumentException("Business name cannot exceed 200 characters", nameof(value));

        Value = value.Trim();
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    public static implicit operator string(BusinessName businessName) => businessName.Value;
    public static explicit operator BusinessName(string value) => new(value);
}

/// <summary>
/// Merchant status enumeration
/// </summary>
public enum MerchantStatus
{
    Pending = 0,
    Active = 1,
    Suspended = 2,
    Inactive = 3
}

/// <summary>
/// Risk profile value object
/// </summary>
public sealed class RiskProfile : ValueObject
{
    public RiskLevel Level { get; }
    public decimal Score { get; }
    public DateTime AssessedAt { get; }

    public RiskProfile(RiskLevel level, decimal score, DateTime assessedAt)
    {
        if (score < 0 || score > 100)
            throw new ArgumentException("Risk score must be between 0 and 100", nameof(score));

        Level = level;
        Score = score;
        AssessedAt = assessedAt;
    }

    public static RiskProfile CreateDefault()
    {
        return new RiskProfile(RiskLevel.Low, 10, DateTime.UtcNow);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Level;
        yield return Score;
        yield return AssessedAt;
    }
}

/// <summary>
/// Risk level enumeration
/// </summary>
public enum RiskLevel
{
    Low = 0,
    Medium = 1,
    High = 2,
    Blocked = 3
}
