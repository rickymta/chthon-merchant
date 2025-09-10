using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Orders;

// ============================================================================
// ORDER QUERY CONTRACTS
// ============================================================================

// Get Order by ID Query
public record GetOrderByIdQuery(
    string OrderId
) : IQuery<GetOrderByIdResponse>;

public record GetOrderByIdResponse(
    string OrderId,
    string MerchantId,
    string Status,
    decimal TotalAmount,
    string Currency,
    OrderCustomerDto Customer,
    OrderShippingDto Shipping,
    OrderBillingDto Billing,
    List<OrderItemReadDto> Items,
    string? PaymentSessionId,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string? Notes
);

// Search Orders Query
public record SearchOrdersQuery(
    string? MerchantId = null,
    string? Status = null,
    string? CustomerId = null,
    decimal? MinAmount = null,
    decimal? MaxAmount = null,
    string? Currency = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 20,
    string? SortBy = null,
    bool SortDescending = true
) : IQuery<SearchOrdersResponse>;

public record SearchOrdersResponse(
    List<OrderSummaryDto> Orders,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages,
    bool HasNextPage,
    bool HasPreviousPage
);

public record OrderSummaryDto(
    string OrderId,
    string MerchantId,
    string Status,
    decimal TotalAmount,
    string Currency,
    string CustomerName,
    string CustomerEmail,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    int ItemCount,
    string? PaymentSessionId
);

// Get Order Items Query
public record GetOrderItemsQuery(
    string OrderId,
    bool IncludeDetails = true
) : IQuery<GetOrderItemsResponse>;

public record GetOrderItemsResponse(
    string OrderId,
    List<OrderItemDetailDto> Items,
    decimal SubTotal,
    decimal TaxAmount,
    decimal ShippingAmount,
    decimal DiscountAmount,
    decimal TotalAmount,
    string Currency
);

public record OrderItemDetailDto(
    string ItemId,
    string ProductId,
    string Name,
    string Description,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    string Currency,
    string? Sku,
    string? Category,
    Dictionary<string, string> Metadata
);

// Get Orders by Customer Query
public record GetOrdersByCustomerQuery(
    string CustomerId,
    string? MerchantId = null,
    string? Status = null,
    int PageNumber = 1,
    int PageSize = 10
) : IQuery<GetOrdersByCustomerResponse>;

public record GetOrdersByCustomerResponse(
    string CustomerId,
    List<CustomerOrderDto> Orders,
    int TotalCount,
    int PageNumber,
    int PageSize
);

public record CustomerOrderDto(
    string OrderId,
    string MerchantId,
    string MerchantName,
    string Status,
    decimal TotalAmount,
    string Currency,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    List<OrderItemSummaryDto> TopItems
);

public record OrderItemSummaryDto(
    string Name,
    int Quantity,
    decimal UnitPrice,
    string Currency
);

// Get Order Analytics Query
public record GetOrderAnalyticsQuery(
    string MerchantId,
    DateTime FromDate,
    DateTime ToDate,
    string? Currency = null,
    string GroupBy = "Day"
) : IQuery<GetOrderAnalyticsResponse>;

public record GetOrderAnalyticsResponse(
    string MerchantId,
    DateTime FromDate,
    DateTime ToDate,
    string Currency,
    string GroupBy,
    List<OrderAnalyticsDataPoint> DataPoints,
    OrderAnalyticsSummary Summary
);

public record OrderAnalyticsDataPoint(
    DateTime Date,
    int OrderCount,
    decimal TotalAmount,
    decimal AverageOrderValue,
    int UniqueCustomers,
    Dictionary<string, int> StatusBreakdown
);

public record OrderAnalyticsSummary(
    int TotalOrders,
    decimal TotalRevenue,
    decimal AverageOrderValue,
    int UniqueCustomers,
    string MostCommonStatus,
    decimal ConversionRate,
    decimal RefundRate
);

// Get Order Status History Query
public record GetOrderStatusHistoryQuery(
    string OrderId
) : IQuery<GetOrderStatusHistoryResponse>;

public record GetOrderStatusHistoryResponse(
    string OrderId,
    List<OrderStatusChangeDto> StatusHistory
);

public record OrderStatusChangeDto(
    string FromStatus,
    string ToStatus,
    DateTime ChangedAt,
    string ChangedBy,
    string? Reason,
    Dictionary<string, object> Metadata
);

// Get Merchant Order Summary Query
public record GetMerchantOrderSummaryQuery(
    string MerchantId,
    DateTime? Date = null
) : IQuery<GetMerchantOrderSummaryResponse>;

public record GetMerchantOrderSummaryResponse(
    string MerchantId,
    DateTime Date,
    MerchantOrderMetrics Today,
    MerchantOrderMetrics ThisWeek,
    MerchantOrderMetrics ThisMonth,
    List<RecentOrderDto> RecentOrders,
    List<TopCustomerDto> TopCustomers,
    List<TopProductDto> TopProducts
);

public record MerchantOrderMetrics(
    int OrderCount,
    decimal TotalRevenue,
    decimal AverageOrderValue,
    int UniqueCustomers,
    decimal CompletionRate,
    decimal RefundRate
);

public record RecentOrderDto(
    string OrderId,
    string CustomerName,
    string Status,
    decimal Amount,
    string Currency,
    DateTime CreatedAt
);

public record TopCustomerDto(
    string CustomerId,
    string Name,
    string Email,
    int OrderCount,
    decimal TotalSpent,
    string Currency,
    DateTime LastOrderDate
);

public record TopProductDto(
    string ProductId,
    string Name,
    int Quantity,
    decimal Revenue,
    string Currency,
    int OrderCount
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record OrderCustomerDto(
    string CustomerId,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    DateTime? DateOfBirth,
    Dictionary<string, string> Metadata
);

public record OrderShippingDto(
    OrderAddressDto Address,
    string Method,
    decimal Cost,
    string Currency,
    DateTime? EstimatedDelivery,
    string? TrackingNumber,
    string? Instructions
);

public record OrderBillingDto(
    OrderAddressDto Address,
    string? CompanyName,
    string? TaxId,
    string? VatId
);

public record OrderAddressDto(
    string Line1,
    string? Line2,
    string City,
    string State,
    string PostalCode,
    string Country,
    string? Region
);

public record OrderItemReadDto(
    string ItemId,
    string ProductId,
    string Name,
    string Description,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    string Currency,
    string? Sku,
    string? Category,
    string? ImageUrl,
    Dictionary<string, string> Metadata
);
