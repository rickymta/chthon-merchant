using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.ValueObjects;
using ChthonPaymentGateway.Shared.Domain.Entities.Merchant;
using ChthonPaymentGateway.Shared.Domain.Events.Order;

namespace ChthonPaymentGateway.Shared.Domain.Entities.Order;

/// <summary>
/// Order Aggregate Root
/// Represents a customer order that requires payment
/// </summary>
public class OrderAggregate : AuditableEntity<OrderId>, IAggregateRoot
{
    private readonly List<OrderItem> _items = new();

    public MerchantId MerchantId { get; private set; } = null!;
    public string? CustomerId { get; private set; }
    public Money TotalAmount { get; private set; } = null!;
    public OrderStatus Status { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string? Reference { get; private set; }
    public CustomerInformation? CustomerInfo { get; private set; }
    public ShippingInformation? ShippingInfo { get; private set; }
    public BillingInformation? BillingInfo { get; private set; }
    public PaymentSessionId? PaymentSessionId { get; private set; }
    public IdempotencyKey? IdempotencyKey { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }

    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();

    private OrderAggregate() : base() { } // EF Constructor

    public OrderAggregate(
        OrderId id,
        MerchantId merchantId,
        Money totalAmount,
        string description,
        string? reference = null,
        IdempotencyKey? idempotencyKey = null) : base(id)
    {
        MerchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        TotalAmount = totalAmount ?? throw new ArgumentNullException(nameof(totalAmount));
        Description = description ?? throw new ArgumentNullException(nameof(description));
        Reference = reference;
        IdempotencyKey = idempotencyKey;
        Status = OrderStatus.Pending;
        ExpiresAt = DateTime.UtcNow.AddHours(1); // Default 1 hour expiry

        AddDomainEvent(new OrderCreatedEvent(Id, MerchantId, TotalAmount.Amount, TotalAmount.Currency.Code));
    }

    public void AddItem(OrderItem item)
    {
        if (item == null)
            throw new ArgumentNullException(nameof(item));

        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot add items to order in {Status} status");

        _items.Add(item);
        RecalculateTotal();

        AddDomainEvent(new OrderItemAddedEvent(Id, item.SKU, item.Quantity, item.UnitPrice.Amount));
    }

    public void RemoveItem(string sku)
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot remove items from order in {Status} status");

        var item = _items.FirstOrDefault(x => x.SKU == sku);
        if (item != null)
        {
            _items.Remove(item);
            RecalculateTotal();

            AddDomainEvent(new OrderItemRemovedEvent(Id, sku));
        }
    }

    public void UpdateCustomerInformation(CustomerInformation customerInfo)
    {
        CustomerInfo = customerInfo ?? throw new ArgumentNullException(nameof(customerInfo));
        AddDomainEvent(new OrderCustomerUpdatedEvent(Id, customerInfo.Email.Value));
    }

    public void UpdateShippingInformation(ShippingInformation shippingInfo)
    {
        ShippingInfo = shippingInfo ?? throw new ArgumentNullException(nameof(shippingInfo));
    }

    public void UpdateBillingInformation(BillingInformation billingInfo)
    {
        BillingInfo = billingInfo ?? throw new ArgumentNullException(nameof(billingInfo));
    }

    public void LinkPaymentSession(PaymentSessionId paymentSessionId)
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot link payment session to order in {Status} status");

        PaymentSessionId = paymentSessionId ?? throw new ArgumentNullException(nameof(paymentSessionId));
        Status = OrderStatus.PaymentPending;

        AddDomainEvent(new OrderPaymentSessionLinkedEvent(Id, paymentSessionId.Value));
    }

    public void MarkAsProcessing()
    {
        if (Status != OrderStatus.PaymentPending)
            throw new InvalidOperationException($"Cannot process order in {Status} status");

        Status = OrderStatus.Processing;
        AddDomainEvent(new OrderStatusChangedEvent(Id, Status.ToString()));
    }

    public void Complete()
    {
        if (Status != OrderStatus.Processing)
            throw new InvalidOperationException($"Cannot complete order in {Status} status");

        Status = OrderStatus.Completed;
        CompletedAt = DateTime.UtcNow;

        AddDomainEvent(new OrderCompletedEvent(Id, TotalAmount.Amount, TotalAmount.Currency.Code));
    }

    public void Cancel(string reason)
    {
        if (Status == OrderStatus.Completed)
            throw new InvalidOperationException("Cannot cancel completed order");

        Status = OrderStatus.Cancelled;
        CancelledAt = DateTime.UtcNow;
        CancellationReason = reason;

        AddDomainEvent(new OrderCancelledEvent(Id, reason));
    }

    public void Expire()
    {
        if (Status == OrderStatus.Pending || Status == OrderStatus.PaymentPending)
        {
            Status = OrderStatus.Expired;
            AddDomainEvent(new OrderExpiredEvent(Id));
        }
    }

    public bool IsExpired()
    {
        return ExpiresAt.HasValue && DateTime.UtcNow > ExpiresAt.Value;
    }

    private void RecalculateTotal()
    {
        if (!_items.Any())
        {
            TotalAmount = Money.Zero(TotalAmount.Currency);
            return;
        }

        var sum = _items.Sum(item => item.TotalPrice.Amount);
        TotalAmount = new Money(sum, TotalAmount.Currency);
    }
}

/// <summary>
/// Order ID value object
/// </summary>
public sealed class OrderId : ValueObject
{
    public string Value { get; }

    public OrderId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Order ID cannot be empty", nameof(value));

        Value = value;
    }

    public static OrderId NewId() => new($"ord_{Guid.NewGuid():N}");

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    public static implicit operator string(OrderId orderId) => orderId.Value;
    public static explicit operator OrderId(string value) => new(value);
}

/// <summary>
/// Order status enumeration
/// </summary>
public enum OrderStatus
{
    Pending = 0,
    PaymentPending = 1,
    Processing = 2,
    Completed = 3,
    Cancelled = 4,
    Expired = 5
}

/// <summary>
/// Order Item entity
/// </summary>
public class OrderItem : Entity<OrderItemId>
{
    public string SKU { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int Quantity { get; private set; }
    public Money UnitPrice { get; private set; } = null!;
    public Money TotalPrice { get; private set; } = null!;
    public string? Category { get; private set; }

    private OrderItem() : base() { } // EF Constructor

    public OrderItem(
        OrderItemId id,
        string sku,
        string name,
        int quantity,
        Money unitPrice,
        string? description = null,
        string? category = null) : base(id)
    {
        SKU = sku ?? throw new ArgumentNullException(nameof(sku));
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Description = description;
        Quantity = quantity > 0 ? quantity : throw new ArgumentException("Quantity must be positive", nameof(quantity));
        UnitPrice = unitPrice ?? throw new ArgumentNullException(nameof(unitPrice));
        Category = category;
        
        TotalPrice = UnitPrice.Multiply(quantity);
    }

    public void UpdateQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        Quantity = quantity;
        TotalPrice = UnitPrice.Multiply(quantity);
    }

    public void UpdatePrice(Money unitPrice)
    {
        UnitPrice = unitPrice ?? throw new ArgumentNullException(nameof(unitPrice));
        TotalPrice = UnitPrice.Multiply(Quantity);
    }
}

/// <summary>
/// Order Item ID value object
/// </summary>
public sealed class OrderItemId : ValueObject
{
    public string Value { get; }

    public OrderItemId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Order item ID cannot be empty", nameof(value));

        Value = value;
    }

    public static OrderItemId NewId() => new($"oi_{Guid.NewGuid():N}");

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}

/// <summary>
/// Customer Information value object
/// </summary>
public sealed class CustomerInformation : ValueObject
{
    public string? CustomerId { get; }
    public Email Email { get; }
    public PhoneNumber? Phone { get; }
    public string? FirstName { get; }
    public string? LastName { get; }
    public DateTime? DateOfBirth { get; }
    public string? IpAddress { get; }
    public string? UserAgent { get; }

    public CustomerInformation(
        Email email,
        string? customerId = null,
        PhoneNumber? phone = null,
        string? firstName = null,
        string? lastName = null,
        DateTime? dateOfBirth = null,
        string? ipAddress = null,
        string? userAgent = null)
    {
        Email = email ?? throw new ArgumentNullException(nameof(email));
        CustomerId = customerId;
        Phone = phone;
        FirstName = firstName;
        LastName = lastName;
        DateOfBirth = dateOfBirth;
        IpAddress = ipAddress;
        UserAgent = userAgent;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return CustomerId;
        yield return Email;
        yield return Phone;
        yield return FirstName;
        yield return LastName;
        yield return DateOfBirth;
        yield return IpAddress;
        yield return UserAgent;
    }
}

/// <summary>
/// Shipping Information value object
/// </summary>
public sealed class ShippingInformation : ValueObject
{
    public string Method { get; }
    public Money Cost { get; }
    public Address Address { get; }
    public string? TrackingNumber { get; }
    public DateTime? EstimatedDelivery { get; }

    public ShippingInformation(
        string method,
        Money cost,
        Address address,
        string? trackingNumber = null,
        DateTime? estimatedDelivery = null)
    {
        Method = method ?? throw new ArgumentNullException(nameof(method));
        Cost = cost ?? throw new ArgumentNullException(nameof(cost));
        Address = address ?? throw new ArgumentNullException(nameof(address));
        TrackingNumber = trackingNumber;
        EstimatedDelivery = estimatedDelivery;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Method;
        yield return Cost;
        yield return Address;
        yield return TrackingNumber;
        yield return EstimatedDelivery;
    }
}

/// <summary>
/// Billing Information value object
/// </summary>
public sealed class BillingInformation : ValueObject
{
    public Address Address { get; }
    public string? TaxId { get; }
    public string? CompanyName { get; }

    public BillingInformation(Address address, string? taxId = null, string? companyName = null)
    {
        Address = address ?? throw new ArgumentNullException(nameof(address));
        TaxId = taxId;
        CompanyName = companyName;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Address;
        yield return TaxId;
        yield return CompanyName;
    }
}
