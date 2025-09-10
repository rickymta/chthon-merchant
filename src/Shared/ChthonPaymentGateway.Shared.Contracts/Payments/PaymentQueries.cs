using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Payments;

// ============================================================================
// PAYMENT QUERY CONTRACTS
// ============================================================================

// Get Payment by ID Query
public record GetPaymentByIdQuery(
    string PaymentId
) : IQuery<GetPaymentByIdResponse>;

public record GetPaymentByIdResponse(
    string PaymentId,
    string MerchantId,
    string OrderId,
    string Status,
    decimal Amount,
    string Currency,
    PaymentMethodReadDto PaymentMethod,
    CustomerPaymentReadDto Customer,
    PaymentGatewayInfoDto Gateway,
    List<PaymentEventDto> Events,
    List<RefundDto> Refunds,
    DateTime CreatedAt,
    DateTime? ProcessedAt,
    DateTime? UpdatedAt,
    Dictionary<string, string> Metadata
);

// Search Payments Query
public record SearchPaymentsQuery(
    string? MerchantId = null,
    string? OrderId = null,
    string? CustomerId = null,
    string? Status = null,
    string? Gateway = null,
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
) : IQuery<SearchPaymentsResponse>;

public record SearchPaymentsResponse(
    List<PaymentSummaryDto> Payments,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages,
    bool HasNextPage,
    bool HasPreviousPage,
    PaymentSearchMetrics Metrics
);

public record PaymentSummaryDto(
    string PaymentId,
    string MerchantId,
    string OrderId,
    string Status,
    decimal Amount,
    string Currency,
    string PaymentMethodType,
    string Gateway,
    string CustomerEmail,
    DateTime CreatedAt,
    DateTime? ProcessedAt,
    bool HasRefunds
);

public record PaymentSearchMetrics(
    int TotalPayments,
    decimal TotalAmount,
    string Currency,
    Dictionary<string, int> StatusBreakdown,
    Dictionary<string, decimal> GatewayBreakdown,
    decimal AverageAmount,
    decimal SuccessRate
);

// Get Payment Events Query
public record GetPaymentEventsQuery(
    string PaymentId,
    string? EventType = null
) : IQuery<GetPaymentEventsResponse>;

public record GetPaymentEventsResponse(
    string PaymentId,
    List<PaymentEventDto> Events,
    int TotalEvents
);

public record PaymentEventDto(
    string EventId,
    string EventType,
    string Status,
    decimal? Amount,
    string? Description,
    DateTime OccurredAt,
    PaymentGatewayResponseDto? GatewayResponse,
    Dictionary<string, object> Data
);

// Get Merchant Payment Analytics Query
public record GetMerchantPaymentAnalyticsQuery(
    string MerchantId,
    DateTime FromDate,
    DateTime ToDate,
    string? Currency = null,
    string GroupBy = "Day"
) : IQuery<GetMerchantPaymentAnalyticsResponse>;

public record GetMerchantPaymentAnalyticsResponse(
    string MerchantId,
    DateTime FromDate,
    DateTime ToDate,
    string Currency,
    string GroupBy,
    List<PaymentAnalyticsDataPoint> DataPoints,
    PaymentAnalyticsSummary Summary
);

public record PaymentAnalyticsDataPoint(
    DateTime Date,
    int PaymentCount,
    decimal TotalAmount,
    decimal SuccessfulAmount,
    decimal RefundedAmount,
    decimal NetAmount,
    decimal SuccessRate,
    decimal AverageAmount,
    Dictionary<string, int> StatusBreakdown,
    Dictionary<string, decimal> GatewayBreakdown
);

public record PaymentAnalyticsSummary(
    int TotalPayments,
    int SuccessfulPayments,
    int FailedPayments,
    decimal TotalVolume,
    decimal SuccessfulVolume,
    decimal RefundedVolume,
    decimal NetVolume,
    decimal SuccessRate,
    decimal RefundRate,
    decimal AverageTransactionValue,
    string TopPaymentMethod,
    string TopGateway
);

// Get Payment Methods Query
public record GetPaymentMethodsQuery(
    string MerchantId,
    string? CustomerId = null,
    bool OnlySaved = false
) : IQuery<GetPaymentMethodsResponse>;

public record GetPaymentMethodsResponse(
    string MerchantId,
    string? CustomerId,
    List<SavedPaymentMethodDto> SavedMethods,
    List<AvailablePaymentMethodDto> AvailableMethods
);

public record SavedPaymentMethodDto(
    string PaymentMethodId,
    string Type,
    string DisplayName,
    string? Last4,
    string? Brand,
    DateTime ExpiryDate,
    bool IsDefault,
    DateTime CreatedAt
);

public record AvailablePaymentMethodDto(
    string Type,
    string Name,
    string Description,
    List<string> SupportedCurrencies,
    decimal MinAmount,
    decimal MaxAmount,
    bool RequiresAuthentication,
    Dictionary<string, object> Configuration
);

// Get Payment Disputes Query
public record GetPaymentDisputesQuery(
    string? PaymentId = null,
    string? MerchantId = null,
    string? Status = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<GetPaymentDisputesResponse>;

public record GetPaymentDisputesResponse(
    List<PaymentDisputeDto> Disputes,
    int TotalCount,
    int PageNumber,
    int PageSize
);

public record PaymentDisputeDto(
    string DisputeId,
    string PaymentId,
    string Status,
    decimal Amount,
    string Currency,
    string ReasonCode,
    string ReasonDescription,
    DateTime CreatedAt,
    DateTime? DueDate,
    DateTime? ResolvedAt,
    List<DisputeEvidenceDto> Evidence
);

public record DisputeEvidenceDto(
    string EvidenceId,
    string Type,
    string Description,
    string? FileUrl,
    DateTime SubmittedAt
);

// Get Refunds Query
public record GetRefundsQuery(
    string? PaymentId = null,
    string? MerchantId = null,
    string? Status = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<GetRefundsResponse>;

public record GetRefundsResponse(
    List<RefundDto> Refunds,
    int TotalCount,
    int PageNumber,
    int PageSize,
    RefundMetrics Metrics
);

public record RefundDto(
    string RefundId,
    string PaymentId,
    string Status,
    decimal Amount,
    string Currency,
    string Reason,
    bool IsPartial,
    DateTime CreatedAt,
    DateTime? ProcessedAt,
    string? FailureReason,
    string RefundReference
);

public record RefundMetrics(
    int TotalRefunds,
    decimal TotalAmount,
    decimal RefundRate,
    Dictionary<string, int> StatusBreakdown,
    Dictionary<string, int> ReasonBreakdown
);

// Get Payment Gateway Status Query
public record GetPaymentGatewayStatusQuery(
    string? Gateway = null
) : IQuery<GetPaymentGatewayStatusResponse>;

public record GetPaymentGatewayStatusResponse(
    List<PaymentGatewayStatusDto> Gateways,
    DateTime LastUpdated
);

public record PaymentGatewayStatusDto(
    string Gateway,
    string Status, // "online", "offline", "degraded"
    string? StatusMessage,
    decimal SuccessRate,
    decimal AverageResponseTime,
    DateTime LastChecked,
    List<string> SupportedMethods,
    List<string> SupportedCurrencies
);

// ============================================================================
// SUPPORTING READ DATA TRANSFER OBJECTS
// ============================================================================

public record PaymentMethodReadDto(
    string Type,
    string DisplayName,
    CardReadDto? Card = null,
    BankTransferReadDto? BankTransfer = null,
    DigitalWalletReadDto? DigitalWallet = null,
    CryptoReadDto? Crypto = null
);

public record CardReadDto(
    string Last4,
    string Brand,
    int ExpiryMonth,
    int ExpiryYear,
    string CardholderName,
    bool IsDebit,
    string? Country = null,
    string? Fingerprint = null
);

public record BankTransferReadDto(
    string BankName,
    string Last4,
    string AccountHolderName,
    string? Country = null
);

public record DigitalWalletReadDto(
    string Provider,
    string Email,
    string? Phone = null
);

public record CryptoReadDto(
    string Currency,
    string WalletAddress,
    string Network
);

public record CustomerPaymentReadDto(
    string CustomerId,
    string Email,
    string? Phone,
    string FirstName,
    string LastName,
    string? IpAddress,
    string? Country
);

public record PaymentGatewayInfoDto(
    string Gateway,
    string TransactionId,
    string Status,
    decimal? ProcessingFee,
    string? ProcessorResponse,
    RiskAssessmentReadDto? RiskAssessment,
    DateTime ProcessedAt
);

public record RiskAssessmentReadDto(
    decimal RiskScore,
    string RiskLevel,
    List<string> RiskFactors,
    string RecommendedAction,
    DateTime AssessedAt
);
