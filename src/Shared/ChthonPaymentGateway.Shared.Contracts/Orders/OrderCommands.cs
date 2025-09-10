using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Orders;

// ============================================================================
// ORDER COMMAND CONTRACTS
// ============================================================================

// Create Order Command
public record CreateOrderCommand(
    string OrderId,
    string MerchantId,
    CustomerInfoDto Customer,
    ShippingInfoDto Shipping,
    BillingInfoDto Billing,
    List<OrderItemDto> Items,
    string Currency = "USD",
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateOrderResponse>;

public record CreateOrderResponse(
    string OrderId,
    string Status,
    decimal TotalAmount,
    string Currency,
    DateTime CreatedAt,
    Dictionary<string, string> Metadata
);

// Add Order Item Command
public record AddOrderItemCommand(
    string OrderId,
    OrderItemDto Item
) : ICommand<AddOrderItemResponse>;

public record AddOrderItemResponse(
    string OrderId,
    string ItemId,
    decimal NewTotalAmount,
    string Currency,
    DateTime UpdatedAt
);

// Remove Order Item Command
public record RemoveOrderItemCommand(
    string OrderId,
    string ItemId
) : ICommand<RemoveOrderItemResponse>;

public record RemoveOrderItemResponse(
    string OrderId,
    string ItemId,
    decimal NewTotalAmount,
    string Currency,
    DateTime UpdatedAt
);

// Update Order Customer Command
public record UpdateOrderCustomerCommand(
    string OrderId,
    CustomerInfoDto Customer
) : ICommand<UpdateOrderCustomerResponse>;

public record UpdateOrderCustomerResponse(
    string OrderId,
    DateTime UpdatedAt
);

// Update Order Shipping Command
public record UpdateOrderShippingCommand(
    string OrderId,
    ShippingInfoDto Shipping
) : ICommand<UpdateOrderShippingResponse>;

public record UpdateOrderShippingResponse(
    string OrderId,
    decimal? NewShippingCost,
    decimal NewTotalAmount,
    string Currency,
    DateTime UpdatedAt
);

// Link Payment Session Command
public record LinkPaymentSessionCommand(
    string OrderId,
    string PaymentSessionId
) : ICommand<LinkPaymentSessionResponse>;

public record LinkPaymentSessionResponse(
    string OrderId,
    string PaymentSessionId,
    DateTime LinkedAt
);

// Complete Order Command
public record CompleteOrderCommand(
    string OrderId,
    string? Notes = null
) : ICommand<CompleteOrderResponse>;

public record CompleteOrderResponse(
    string OrderId,
    string Status,
    DateTime CompletedAt
);

// Cancel Order Command
public record CancelOrderCommand(
    string OrderId,
    string Reason
) : ICommand<CancelOrderResponse>;

public record CancelOrderResponse(
    string OrderId,
    string Status,
    DateTime CancelledAt,
    string Reason
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record CustomerInfoDto(
    string CustomerId,
    string FirstName,
    string LastName,
    string Email,
    string? Phone = null,
    DateTime? DateOfBirth = null,
    Dictionary<string, string> Metadata = null!
);

public record ShippingInfoDto(
    AddressDto Address,
    string Method,
    decimal Cost,
    string Currency,
    DateTime? EstimatedDelivery = null,
    string? TrackingNumber = null,
    string? Instructions = null
);

public record BillingInfoDto(
    AddressDto Address,
    string? CompanyName = null,
    string? TaxId = null,
    string? VatId = null
);

public record AddressDto(
    string Line1,
    string? Line2,
    string City,
    string State,
    string PostalCode,
    string Country,
    string? Region = null
);

public record OrderItemDto(
    string ItemId,
    string ProductId,
    string Name,
    string Description,
    decimal UnitPrice,
    int Quantity,
    string Currency,
    string? Sku = null,
    string? Category = null,
    Dictionary<string, string> Metadata = null!
);
