using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.Enums;
using ChthonPaymentGateway.Shared.Domain.Entities;

namespace ChthonPaymentGateway.Shared.Domain.Aggregates;

// ============================================================================
// ORDER AGGREGATE ROOT
// ============================================================================
public class OrderAggregate : BaseEntity, IAggregateRoot
{
    // Properties
    public string MerchantId { get; private set; } = string.Empty;
    public string ExternalOrderId { get; private set; } = string.Empty;
    public OrderStatus Status { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string CustomerEmail { get; private set; } = string.Empty;
    public string CustomerName { get; private set; } = string.Empty;
    public string CustomerPhone { get; private set; } = string.Empty;
    public BillingAddress BillingAddress { get; private set; } = null!;
    public ShippingAddress? ShippingAddress { get; private set; }
    public DateTime OrderDate { get; private set; }
    public DateTime? ExpiryDate { get; private set; }
    public string? FailureReason { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();
    public List<OrderItem> Items { get; private set; } = new();
    public List<PaymentSession> PaymentSessions { get; private set; } = new();

    // Constructor
    private OrderAggregate() { } // For EF Core

    public OrderAggregate(
        string merchantId,
        string externalOrderId,
        decimal amount,
        string currency,
        string description,
        string customerEmail,
        string customerName,
        string customerPhone,
        BillingAddress billingAddress,
        ShippingAddress? shippingAddress = null,
        Dictionary<string, string>? metadata = null,
        List<OrderItem>? items = null)
    {
        Id = Guid.NewGuid();
        MerchantId = merchantId;
        ExternalOrderId = externalOrderId;
        Amount = amount;
        Currency = currency;
        Description = description;
        CustomerEmail = customerEmail;
        CustomerName = customerName;
        CustomerPhone = customerPhone;
        BillingAddress = billingAddress;
        ShippingAddress = shippingAddress;
        Status = OrderStatus.Pending;
        OrderDate = DateTime.UtcNow;
        ExpiryDate = DateTime.UtcNow.AddMinutes(30); // Default 30 minutes
        Metadata = metadata ?? new Dictionary<string, string>();
        Items = items ?? new List<OrderItem>();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    // Methods
    public void UpdateStatus(OrderStatus status, string? failureReason = null)
    {
        Status = status;
        FailureReason = failureReason;
        UpdatedAt = DateTime.UtcNow;
        
        // Add domain event
        AddDomainEvent(new OrderStatusChangedEvent(Id, status, failureReason));
    }

    public void AddPaymentSession(PaymentSession paymentSession)
    {
        PaymentSessions.Add(paymentSession);
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateExpiry(DateTime expiryDate)
    {
        ExpiryDate = expiryDate;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddMetadata(string key, string value)
    {
        Metadata[key] = value;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddOrderItem(OrderItem item)
    {
        Items.Add(item);
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsExpired() => ExpiryDate.HasValue && ExpiryDate.Value < DateTime.UtcNow;

    public decimal GetTotalAmount() => Items.Sum(i => i.Price * i.Quantity);
}

// ============================================================================
// VALUE OBJECTS
// ============================================================================
public class BillingAddress
{
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
}

public class ShippingAddress
{
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string? DeliveryInstructions { get; set; }
}

public class OrderItem
{
    public string ProductId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public string? Sku { get; set; }
    public string? Category { get; set; }
    public Dictionary<string, string> Metadata { get; set; } = new();
}

// ============================================================================
// DOMAIN EVENTS
// ============================================================================
public class OrderStatusChangedEvent : BaseDomainEvent
{
    public Guid OrderId { get; }
    public OrderStatus NewStatus { get; }
    public string? FailureReason { get; }

    public OrderStatusChangedEvent(Guid orderId, OrderStatus newStatus, string? failureReason = null)
    {
        OrderId = orderId;
        NewStatus = newStatus;
        FailureReason = failureReason;
    }
}
