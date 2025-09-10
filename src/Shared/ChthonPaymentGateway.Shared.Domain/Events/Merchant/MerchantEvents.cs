using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.Entities.Merchant;

namespace ChthonPaymentGateway.Shared.Domain.Events.Merchant;

/// <summary>
/// Event raised when a new merchant is registered
/// </summary>
public sealed class MerchantRegisteredEvent : DomainEvent
{
    public MerchantId MerchantId { get; }
    public string BusinessName { get; }
    public string ContactEmail { get; }

    public MerchantRegisteredEvent(MerchantId merchantId, string businessName, string contactEmail)
    {
        MerchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        BusinessName = businessName ?? throw new ArgumentNullException(nameof(businessName));
        ContactEmail = contactEmail ?? throw new ArgumentNullException(nameof(contactEmail));
    }
}

/// <summary>
/// Event raised when merchant contact information is updated
/// </summary>
public sealed class MerchantContactUpdatedEvent : DomainEvent
{
    public MerchantId MerchantId { get; }
    public string Email { get; }
    public string? Phone { get; }

    public MerchantContactUpdatedEvent(MerchantId merchantId, string email, string? phone)
    {
        MerchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        Email = email ?? throw new ArgumentNullException(nameof(email));
        Phone = phone;
    }
}

/// <summary>
/// Event raised when merchant business address is updated
/// </summary>
public sealed class MerchantAddressUpdatedEvent : DomainEvent
{
    public MerchantId MerchantId { get; }
    public string NewAddress { get; }

    public MerchantAddressUpdatedEvent(MerchantId merchantId, string newAddress)
    {
        MerchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        NewAddress = newAddress ?? throw new ArgumentNullException(nameof(newAddress));
    }
}

/// <summary>
/// Event raised when a merchant is activated
/// </summary>
public sealed class MerchantActivatedEvent : DomainEvent
{
    public MerchantId MerchantId { get; }
    public string ActivatedBy { get; }

    public MerchantActivatedEvent(MerchantId merchantId, string activatedBy)
    {
        MerchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        ActivatedBy = activatedBy ?? throw new ArgumentNullException(nameof(activatedBy));
    }
}

/// <summary>
/// Event raised when a merchant is suspended
/// </summary>
public sealed class MerchantSuspendedEvent : DomainEvent
{
    public MerchantId MerchantId { get; }
    public string Reason { get; }
    public string SuspendedBy { get; }

    public MerchantSuspendedEvent(MerchantId merchantId, string reason, string suspendedBy)
    {
        MerchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        Reason = reason ?? throw new ArgumentNullException(nameof(reason));
        SuspendedBy = suspendedBy ?? throw new ArgumentNullException(nameof(suspendedBy));
    }
}

/// <summary>
/// Event raised when a merchant is deactivated
/// </summary>
public sealed class MerchantDeactivatedEvent : DomainEvent
{
    public MerchantId MerchantId { get; }
    public string Reason { get; }
    public string DeactivatedBy { get; }

    public MerchantDeactivatedEvent(MerchantId merchantId, string reason, string deactivatedBy)
    {
        MerchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        Reason = reason ?? throw new ArgumentNullException(nameof(reason));
        DeactivatedBy = deactivatedBy ?? throw new ArgumentNullException(nameof(deactivatedBy));
    }
}

/// <summary>
/// Event raised when a payment method is added to a merchant
/// </summary>
public sealed class PaymentMethodAddedEvent : DomainEvent
{
    public MerchantId MerchantId { get; }
    public string PaymentMethodType { get; }
    public bool Enabled { get; }

    public PaymentMethodAddedEvent(MerchantId merchantId, string paymentMethodType, bool enabled)
    {
        MerchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        PaymentMethodType = paymentMethodType ?? throw new ArgumentNullException(nameof(paymentMethodType));
        Enabled = enabled;
    }
}

/// <summary>
/// Event raised when a payment method is updated
/// </summary>
public sealed class PaymentMethodUpdatedEvent : DomainEvent
{
    public MerchantId MerchantId { get; }
    public string PaymentMethodType { get; }
    public bool Enabled { get; }
    public decimal? FeeAmount { get; }

    public PaymentMethodUpdatedEvent(MerchantId merchantId, string paymentMethodType, bool enabled, decimal? feeAmount)
    {
        MerchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        PaymentMethodType = paymentMethodType ?? throw new ArgumentNullException(nameof(paymentMethodType));
        Enabled = enabled;
        FeeAmount = feeAmount;
    }
}

/// <summary>
/// Event raised when a webhook is added to a merchant
/// </summary>
public sealed class WebhookAddedEvent : DomainEvent
{
    public MerchantId MerchantId { get; }
    public string WebhookUrl { get; }
    public int EventCount { get; }

    public WebhookAddedEvent(MerchantId merchantId, string webhookUrl, int eventCount)
    {
        MerchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        WebhookUrl = webhookUrl ?? throw new ArgumentNullException(nameof(webhookUrl));
        EventCount = eventCount;
    }
}

/// <summary>
/// Event raised when merchant risk profile is updated
/// </summary>
public sealed class MerchantRiskUpdatedEvent : DomainEvent
{
    public MerchantId MerchantId { get; }
    public string RiskLevel { get; }
    public decimal RiskScore { get; }

    public MerchantRiskUpdatedEvent(MerchantId merchantId, string riskLevel, decimal riskScore)
    {
        MerchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        RiskLevel = riskLevel ?? throw new ArgumentNullException(nameof(riskLevel));
        RiskScore = riskScore;
    }
}

/// <summary>
/// Event raised when a contract is added to a merchant
/// </summary>
public sealed class MerchantContractAddedEvent : DomainEvent
{
    public MerchantId MerchantId { get; }
    public string ContractId { get; }
    public string ContractType { get; }

    public MerchantContractAddedEvent(MerchantId merchantId, string contractId, string contractType)
    {
        MerchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        ContractId = contractId ?? throw new ArgumentNullException(nameof(contractId));
        ContractType = contractType ?? throw new ArgumentNullException(nameof(contractType));
    }
}
