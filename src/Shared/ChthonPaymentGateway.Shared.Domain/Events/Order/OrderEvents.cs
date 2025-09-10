using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.Entities.Order;

namespace ChthonPaymentGateway.Shared.Domain.Events.Order;

/// <summary>
/// Event raised when a new order is created
/// </summary>
public sealed class OrderCreatedEvent : DomainEvent
{
    public OrderId OrderId { get; }
    public string MerchantId { get; }
    public decimal Amount { get; }
    public string Currency { get; }

    public OrderCreatedEvent(OrderId orderId, string merchantId, decimal amount, string currency)
    {
        OrderId = orderId ?? throw new ArgumentNullException(nameof(orderId));
        MerchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        Amount = amount;
        Currency = currency ?? throw new ArgumentNullException(nameof(currency));
    }
}

/// <summary>
/// Event raised when an item is added to an order
/// </summary>
public sealed class OrderItemAddedEvent : DomainEvent
{
    public OrderId OrderId { get; }
    public string SKU { get; }
    public int Quantity { get; }
    public decimal UnitPrice { get; }

    public OrderItemAddedEvent(OrderId orderId, string sku, int quantity, decimal unitPrice)
    {
        OrderId = orderId ?? throw new ArgumentNullException(nameof(orderId));
        SKU = sku ?? throw new ArgumentNullException(nameof(sku));
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}

/// <summary>
/// Event raised when an item is removed from an order
/// </summary>
public sealed class OrderItemRemovedEvent : DomainEvent
{
    public OrderId OrderId { get; }
    public string SKU { get; }

    public OrderItemRemovedEvent(OrderId orderId, string sku)
    {
        OrderId = orderId ?? throw new ArgumentNullException(nameof(orderId));
        SKU = sku ?? throw new ArgumentNullException(nameof(sku));
    }
}

/// <summary>
/// Event raised when order customer information is updated
/// </summary>
public sealed class OrderCustomerUpdatedEvent : DomainEvent
{
    public OrderId OrderId { get; }
    public string CustomerEmail { get; }

    public OrderCustomerUpdatedEvent(OrderId orderId, string customerEmail)
    {
        OrderId = orderId ?? throw new ArgumentNullException(nameof(orderId));
        CustomerEmail = customerEmail ?? throw new ArgumentNullException(nameof(customerEmail));
    }
}

/// <summary>
/// Event raised when a payment session is linked to an order
/// </summary>
public sealed class OrderPaymentSessionLinkedEvent : DomainEvent
{
    public OrderId OrderId { get; }
    public string PaymentSessionId { get; }

    public OrderPaymentSessionLinkedEvent(OrderId orderId, string paymentSessionId)
    {
        OrderId = orderId ?? throw new ArgumentNullException(nameof(orderId));
        PaymentSessionId = paymentSessionId ?? throw new ArgumentNullException(nameof(paymentSessionId));
    }
}

/// <summary>
/// Event raised when order status changes
/// </summary>
public sealed class OrderStatusChangedEvent : DomainEvent
{
    public OrderId OrderId { get; }
    public string NewStatus { get; }

    public OrderStatusChangedEvent(OrderId orderId, string newStatus)
    {
        OrderId = orderId ?? throw new ArgumentNullException(nameof(orderId));
        NewStatus = newStatus ?? throw new ArgumentNullException(nameof(newStatus));
    }
}

/// <summary>
/// Event raised when an order is completed
/// </summary>
public sealed class OrderCompletedEvent : DomainEvent
{
    public OrderId OrderId { get; }
    public decimal Amount { get; }
    public string Currency { get; }

    public OrderCompletedEvent(OrderId orderId, decimal amount, string currency)
    {
        OrderId = orderId ?? throw new ArgumentNullException(nameof(orderId));
        Amount = amount;
        Currency = currency ?? throw new ArgumentNullException(nameof(currency));
    }
}

/// <summary>
/// Event raised when an order is cancelled
/// </summary>
public sealed class OrderCancelledEvent : DomainEvent
{
    public OrderId OrderId { get; }
    public string Reason { get; }

    public OrderCancelledEvent(OrderId orderId, string reason)
    {
        OrderId = orderId ?? throw new ArgumentNullException(nameof(orderId));
        Reason = reason ?? throw new ArgumentNullException(nameof(reason));
    }
}

/// <summary>
/// Event raised when an order expires
/// </summary>
public sealed class OrderExpiredEvent : DomainEvent
{
    public OrderId OrderId { get; }

    public OrderExpiredEvent(OrderId orderId)
    {
        OrderId = orderId ?? throw new ArgumentNullException(nameof(orderId));
    }
}
