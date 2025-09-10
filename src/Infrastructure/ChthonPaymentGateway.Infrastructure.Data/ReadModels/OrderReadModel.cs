using MongoDB.Bson.Serialization.Attributes;
using ChthonPaymentGateway.Infrastructure.Data.DatabaseContext;

namespace ChthonPaymentGateway.Infrastructure.Data.ReadModels;

/// <summary>
/// Order Read Model for MongoDB queries
/// Optimized for order tracking and reporting
/// </summary>
public class OrderReadModel : BaseReadModel
{
    [BsonElement("order_id")]
    public string OrderId { get; set; } = string.Empty;

    [BsonElement("merchant_id")]
    public string MerchantId { get; set; } = string.Empty;

    [BsonElement("payment_session_id")]
    public string? PaymentSessionId { get; set; }

    [BsonElement("customer_id")]
    public string? CustomerId { get; set; }

    [BsonElement("amount")]
    public decimal Amount { get; set; }

    [BsonElement("currency")]
    public string Currency { get; set; } = string.Empty;

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("description")]
    public string Description { get; set; } = string.Empty;

    [BsonElement("reference")]
    public string? Reference { get; set; }

    [BsonElement("metadata")]
    public Dictionary<string, string> Metadata { get; set; } = new();

    [BsonElement("items")]
    public List<OrderItemInfo> Items { get; set; } = new();

    [BsonElement("customer_info")]
    public CustomerInfo CustomerInfo { get; set; } = new();

    [BsonElement("shipping_info")]
    public ShippingInfo? ShippingInfo { get; set; }

    [BsonElement("billing_info")]
    public BillingInfo? BillingInfo { get; set; }

    [BsonElement("payment_attempts")]
    public List<PaymentAttemptInfo> PaymentAttempts { get; set; } = new();

    [BsonElement("expires_at")]
    public DateTime? ExpiresAt { get; set; }

    [BsonElement("completed_at")]
    public DateTime? CompletedAt { get; set; }

    [BsonElement("cancelled_at")]
    public DateTime? CancelledAt { get; set; }

    [BsonElement("cancellation_reason")]
    public string? CancellationReason { get; set; }

    [BsonElement("idempotency_key")]
    public string? IdempotencyKey { get; set; }
}

public class OrderItemInfo
{
    [BsonElement("sku")]
    public string SKU { get; set; } = string.Empty;

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("description")]
    public string? Description { get; set; }

    [BsonElement("quantity")]
    public int Quantity { get; set; }

    [BsonElement("unit_price")]
    public decimal UnitPrice { get; set; }

    [BsonElement("total_price")]
    public decimal TotalPrice { get; set; }

    [BsonElement("category")]
    public string? Category { get; set; }

    [BsonElement("metadata")]
    public Dictionary<string, string> Metadata { get; set; } = new();
}

public class CustomerInfo
{
    [BsonElement("customer_id")]
    public string? CustomerId { get; set; }

    [BsonElement("email")]
    public string Email { get; set; } = string.Empty;

    [BsonElement("phone")]
    public string? Phone { get; set; }

    [BsonElement("first_name")]
    public string? FirstName { get; set; }

    [BsonElement("last_name")]
    public string? LastName { get; set; }

    [BsonElement("date_of_birth")]
    public DateTime? DateOfBirth { get; set; }

    [BsonElement("ip_address")]
    public string? IpAddress { get; set; }

    [BsonElement("user_agent")]
    public string? UserAgent { get; set; }

    [BsonElement("locale")]
    public string? Locale { get; set; }
}

public class ShippingInfo
{
    [BsonElement("method")]
    public string Method { get; set; } = string.Empty;

    [BsonElement("cost")]
    public decimal Cost { get; set; }

    [BsonElement("address")]
    public AddressInfo Address { get; set; } = new();

    [BsonElement("tracking_number")]
    public string? TrackingNumber { get; set; }

    [BsonElement("estimated_delivery")]
    public DateTime? EstimatedDelivery { get; set; }

    [BsonElement("shipped_at")]
    public DateTime? ShippedAt { get; set; }

    [BsonElement("delivered_at")]
    public DateTime? DeliveredAt { get; set; }
}

public class BillingInfo
{
    [BsonElement("address")]
    public AddressInfo Address { get; set; } = new();

    [BsonElement("tax_id")]
    public string? TaxId { get; set; }

    [BsonElement("company_name")]
    public string? CompanyName { get; set; }
}

public class AddressInfo
{
    [BsonElement("line1")]
    public string Line1 { get; set; } = string.Empty;

    [BsonElement("line2")]
    public string? Line2 { get; set; }

    [BsonElement("city")]
    public string City { get; set; } = string.Empty;

    [BsonElement("state")]
    public string State { get; set; } = string.Empty;

    [BsonElement("postal_code")]
    public string PostalCode { get; set; } = string.Empty;

    [BsonElement("country")]
    public string Country { get; set; } = string.Empty;
}

public class PaymentAttemptInfo
{
    [BsonElement("payment_id")]
    public string PaymentId { get; set; } = string.Empty;

    [BsonElement("method")]
    public string Method { get; set; } = string.Empty;

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("amount")]
    public decimal Amount { get; set; }

    [BsonElement("fee")]
    public decimal Fee { get; set; }

    [BsonElement("acquirer")]
    public string? Acquirer { get; set; }

    [BsonElement("acquirer_reference")]
    public string? AcquirerReference { get; set; }

    [BsonElement("failure_reason")]
    public string? FailureReason { get; set; }

    [BsonElement("failure_code")]
    public string? FailureCode { get; set; }

    [BsonElement("attempted_at")]
    public DateTime AttemptedAt { get; set; }

    [BsonElement("completed_at")]
    public DateTime? CompletedAt { get; set; }
}
