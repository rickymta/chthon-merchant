using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.ValueObjects;

namespace ChthonPaymentGateway.Shared.Domain.Entities.Merchant;

/// <summary>
/// Payment Method entity
/// </summary>
public class PaymentMethod : Entity<PaymentMethodId>
{
    public PaymentMethodType Type { get; private set; }
    public bool Enabled { get; private set; }
    public Money? ProcessingFee { get; private set; }
    public decimal FeePercentage { get; private set; }
    public Currency Currency { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private PaymentMethod() : base() { } // EF Constructor

    public PaymentMethod(
        PaymentMethodId id,
        PaymentMethodType type,
        bool enabled,
        Currency currency,
        Money? processingFee = null,
        decimal feePercentage = 0) : base(id)
    {
        Type = type;
        Enabled = enabled;
        Currency = currency ?? throw new ArgumentNullException(nameof(currency));
        ProcessingFee = processingFee;
        FeePercentage = feePercentage;
        CreatedAt = DateTime.UtcNow;
    }

    public void UpdateStatus(bool enabled)
    {
        Enabled = enabled;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateFee(Money fee)
    {
        if (fee.Currency != Currency)
            throw new InvalidOperationException("Fee currency must match payment method currency");

        ProcessingFee = fee;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateFeePercentage(decimal percentage)
    {
        if (percentage < 0 || percentage > 100)
            throw new ArgumentException("Fee percentage must be between 0 and 100", nameof(percentage));

        FeePercentage = percentage;
        UpdatedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Payment Method ID value object
/// </summary>
public sealed class PaymentMethodId : ValueObject
{
    public string Value { get; }

    public PaymentMethodId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Payment method ID cannot be empty", nameof(value));

        Value = value;
    }

    public static PaymentMethodId NewId() => new($"pm_{Guid.NewGuid():N}");

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}

/// <summary>
/// Payment Method Type enumeration
/// </summary>
public enum PaymentMethodType
{
    CreditCard = 1,
    DebitCard = 2,
    BankTransfer = 3,
    DigitalWallet = 4,
    ApplePay = 5,
    GooglePay = 6,
    SamsungPay = 7,
    Cryptocurrency = 8,
    BNPL = 9 // Buy Now Pay Later
}

/// <summary>
/// Webhook entity
/// </summary>
public class Webhook : Entity<WebhookId>
{
    private readonly List<string> _events = new();

    public WebhookUrl Url { get; private set; } = null!;
    public IReadOnlyList<string> Events => _events.AsReadOnly();
    public string Secret { get; private set; } = string.Empty;
    public bool Enabled { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? LastTriggeredAt { get; private set; }
    public int FailureCount { get; private set; }

    private Webhook() : base() { } // EF Constructor

    public Webhook(
        WebhookId id,
        WebhookUrl url,
        IEnumerable<string> events,
        string secret,
        bool enabled = true) : base(id)
    {
        Url = url ?? throw new ArgumentNullException(nameof(url));
        Secret = secret ?? throw new ArgumentNullException(nameof(secret));
        Enabled = enabled;
        CreatedAt = DateTime.UtcNow;
        
        _events.AddRange(events ?? throw new ArgumentNullException(nameof(events)));
        
        if (!_events.Any())
            throw new ArgumentException("Webhook must have at least one event", nameof(events));
    }

    public void UpdateUrl(WebhookUrl url)
    {
        Url = url ?? throw new ArgumentNullException(nameof(url));
    }

    public void UpdateEvents(IEnumerable<string> events)
    {
        _events.Clear();
        _events.AddRange(events ?? throw new ArgumentNullException(nameof(events)));
        
        if (!_events.Any())
            throw new ArgumentException("Webhook must have at least one event", nameof(events));
    }

    public void Enable() => Enabled = true;
    public void Disable() => Enabled = false;

    public void RecordTrigger(bool success)
    {
        LastTriggeredAt = DateTime.UtcNow;
        
        if (!success)
            FailureCount++;
        else
            FailureCount = 0; // Reset on success
    }
}

/// <summary>
/// Webhook ID value object
/// </summary>
public sealed class WebhookId : ValueObject
{
    public string Value { get; }

    public WebhookId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Webhook ID cannot be empty", nameof(value));

        Value = value;
    }

    public static WebhookId NewId() => new($"wh_{Guid.NewGuid():N}");

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}

/// <summary>
/// Webhook URL value object
/// </summary>
public sealed class WebhookUrl : ValueObject
{
    public string Value { get; }

    public WebhookUrl(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Webhook URL cannot be empty", nameof(value));

        if (!IsValidUrl(value))
            throw new ArgumentException("Invalid webhook URL format", nameof(value));

        Value = value;
    }

    private static bool IsValidUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    public static implicit operator string(WebhookUrl url) => url.Value;
    public static explicit operator WebhookUrl(string url) => new(url);
}

/// <summary>
/// Merchant Contract entity
/// </summary>
public class MerchantContract : Entity<MerchantContractId>
{
    public MerchantContractType Type { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string Version { get; private set; } = string.Empty;
    public DateTime EffectiveDate { get; private set; }
    public DateTime? ExpirationDate { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;

    private MerchantContract() : base() { } // EF Constructor

    public MerchantContract(
        MerchantContractId id,
        MerchantContractType type,
        string title,
        string content,
        string version,
        DateTime effectiveDate,
        DateTime? expirationDate,
        string createdBy) : base(id)
    {
        Type = type;
        Title = title ?? throw new ArgumentNullException(nameof(title));
        Content = content ?? throw new ArgumentNullException(nameof(content));
        Version = version ?? throw new ArgumentNullException(nameof(version));
        EffectiveDate = effectiveDate;
        ExpirationDate = expirationDate;
        CreatedBy = createdBy ?? throw new ArgumentNullException(nameof(createdBy));
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }

    public void Terminate(DateTime terminationDate)
    {
        ExpirationDate = terminationDate;
        IsActive = false;
    }

    public bool IsValidAt(DateTime date)
    {
        return IsActive && 
               date >= EffectiveDate && 
               (ExpirationDate == null || date <= ExpirationDate);
    }
}

/// <summary>
/// Merchant Contract ID value object
/// </summary>
public sealed class MerchantContractId : ValueObject
{
    public string Value { get; }

    public MerchantContractId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Contract ID cannot be empty", nameof(value));

        Value = value;
    }

    public static MerchantContractId NewId() => new($"ctc_{Guid.NewGuid():N}");

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}

/// <summary>
/// Merchant Contract Type enumeration
/// </summary>
public enum MerchantContractType
{
    ServiceAgreement = 1,
    ProcessingAgreement = 2,
    SettlementTerms = 3,
    PrivacyPolicy = 4,
    ComplianceAgreement = 5
}
