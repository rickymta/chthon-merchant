using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.Enums;

namespace ChthonPaymentGateway.Shared.Domain.Entities;

// ============================================================================
// PAYMENT METHOD ENTITY
// ============================================================================
public class PaymentMethodEntity : BaseEntity
{
    // Properties
    public PaymentMethod Type { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsEnabled { get; private set; }
    public decimal MinAmount { get; private set; }
    public decimal MaxAmount { get; private set; }
    public List<string> SupportedCurrencies { get; private set; } = new();
    public Dictionary<string, string> Configuration { get; private set; } = new();
    public Dictionary<string, string> Metadata { get; private set; } = new();

    // Constructor
    private PaymentMethodEntity() { } // For EF Core

    public PaymentMethodEntity(
        PaymentMethod type,
        string name,
        string displayName,
        string? description = null,
        decimal minAmount = 0,
        decimal maxAmount = decimal.MaxValue,
        List<string>? supportedCurrencies = null,
        Dictionary<string, string>? configuration = null,
        Dictionary<string, string>? metadata = null)
    {
        Type = type;
        Name = name;
        DisplayName = displayName;
        Description = description;
        MinAmount = minAmount;
        MaxAmount = maxAmount;
        SupportedCurrencies = supportedCurrencies ?? new List<string>();
        Configuration = configuration ?? new Dictionary<string, string>();
        Metadata = metadata ?? new Dictionary<string, string>();
        IsEnabled = true;
    }

    // Methods
    public void Enable()
    {
        IsEnabled = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Disable()
    {
        IsEnabled = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateLimits(decimal minAmount, decimal maxAmount)
    {
        MinAmount = minAmount;
        MaxAmount = maxAmount;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddCurrency(string currency)
    {
        if (!SupportedCurrencies.Contains(currency))
        {
            SupportedCurrencies.Add(currency);
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public void RemoveCurrency(string currency)
    {
        if (SupportedCurrencies.Contains(currency))
        {
            SupportedCurrencies.Remove(currency);
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public void UpdateConfiguration(Dictionary<string, string> configuration)
    {
        Configuration = configuration;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool SupportsCurrency(string currency) => SupportedCurrencies.Contains(currency);

    public bool IsAmountValid(decimal amount) => amount >= MinAmount && amount <= MaxAmount;
}
