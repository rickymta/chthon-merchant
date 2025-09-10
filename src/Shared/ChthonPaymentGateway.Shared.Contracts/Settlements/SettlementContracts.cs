using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Settlements;

// ============================================================================
// SETTLEMENT COMMAND CONTRACTS
// ============================================================================

// Create Settlement Batch Command
public record CreateSettlementBatchCommand(
    string MerchantId,
    DateTime SettlementDate,
    string Currency,
    List<string> TransactionIds,
    SettlementScheduleDto Schedule,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateSettlementBatchResponse>;

public record CreateSettlementBatchResponse(
    string SettlementBatchId,
    string MerchantId,
    decimal TotalAmount,
    decimal FeesAmount,
    decimal NetAmount,
    string Currency,
    DateTime ScheduledDate,
    string Status,
    int TransactionCount
);

// Process Settlement Command
public record ProcessSettlementCommand(
    string SettlementBatchId,
    PayoutMethodDto PayoutMethod,
    string? ProcessingNote = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<ProcessSettlementResponse>;

public record ProcessSettlementResponse(
    string SettlementId,
    string SettlementBatchId,
    decimal ProcessedAmount,
    string PayoutReference,
    DateTime ProcessedAt,
    string Status,
    DateTime? EstimatedArrival
);

// Cancel Settlement Command
public record CancelSettlementCommand(
    string SettlementBatchId,
    string CancellationReason,
    Dictionary<string, string> Metadata = null!
) : ICommand<CancelSettlementResponse>;

public record CancelSettlementResponse(
    string SettlementBatchId,
    string Status,
    DateTime CancelledAt,
    string CancellationReason,
    decimal RefundedAmount
);

// Retry Failed Settlement Command
public record RetryFailedSettlementCommand(
    string SettlementBatchId,
    PayoutMethodDto? AlternativePayoutMethod = null,
    string? RetryNote = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<RetryFailedSettlementResponse>;

public record RetryFailedSettlementResponse(
    string NewSettlementId,
    string OriginalSettlementBatchId,
    decimal RetryAmount,
    DateTime RetryInitiatedAt,
    string Status
);

// Create Settlement Schedule Command
public record CreateSettlementScheduleCommand(
    string MerchantId,
    SettlementFrequency Frequency,
    SettlementConfigDto Configuration,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateSettlementScheduleResponse>;

public record CreateSettlementScheduleResponse(
    string ScheduleId,
    string MerchantId,
    string Frequency,
    DateTime NextSettlementDate,
    bool IsActive,
    DateTime CreatedAt
);

// Update Settlement Schedule Command
public record UpdateSettlementScheduleCommand(
    string ScheduleId,
    SettlementFrequency? Frequency = null,
    SettlementConfigDto? Configuration = null,
    bool? IsActive = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateSettlementScheduleResponse>;

public record UpdateSettlementScheduleResponse(
    string ScheduleId,
    string Frequency,
    DateTime NextSettlementDate,
    bool IsActive,
    DateTime UpdatedAt
);

// Hold Settlement Command
public record HoldSettlementCommand(
    string SettlementBatchId,
    string HoldReason,
    DateTime? HoldUntil = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<HoldSettlementResponse>;

public record HoldSettlementResponse(
    string SettlementBatchId,
    string Status,
    DateTime HeldAt,
    DateTime? HoldUntil,
    string HoldReason
);

// Release Settlement Hold Command
public record ReleaseSettlementHoldCommand(
    string SettlementBatchId,
    string ReleaseReason,
    Dictionary<string, string> Metadata = null!
) : ICommand<ReleaseSettlementHoldResponse>;

public record ReleaseSettlementHoldResponse(
    string SettlementBatchId,
    string Status,
    DateTime ReleasedAt,
    string ReleaseReason
);

// ============================================================================
// SETTLEMENT QUERY CONTRACTS
// ============================================================================

// Get Settlement Batch Query
public record GetSettlementBatchQuery(
    string SettlementBatchId
) : IQuery<GetSettlementBatchResponse>;

public record GetSettlementBatchResponse(
    string SettlementBatchId,
    string MerchantId,
    string MerchantName,
    DateTime SettlementDate,
    decimal GrossAmount,
    decimal FeesAmount,
    decimal NetAmount,
    string Currency,
    string Status,
    List<SettlementTransactionDto> Transactions,
    List<SettlementFeeDto> Fees,
    SettlementPayoutDto? Payout,
    DateTime CreatedAt,
    DateTime? ProcessedAt,
    Dictionary<string, string> Metadata
);

// Get Settlement Details Query
public record GetSettlementDetailsQuery(
    string SettlementId
) : IQuery<GetSettlementDetailsResponse>;

public record GetSettlementDetailsResponse(
    string SettlementId,
    string SettlementBatchId,
    string MerchantId,
    decimal Amount,
    string Currency,
    string Status,
    PayoutMethodReadDto PayoutMethod,
    string? PayoutReference,
    DateTime InitiatedAt,
    DateTime? CompletedAt,
    string? FailureReason,
    int RetryCount,
    DateTime? EstimatedArrival,
    Dictionary<string, string> Metadata
);

// Search Settlements Query
public record SearchSettlementsQuery(
    string? MerchantId = null,
    string? Status = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? Currency = null,
    decimal? MinAmount = null,
    decimal? MaxAmount = null,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<SearchSettlementsResponse>;

public record SearchSettlementsResponse(
    List<SettlementSummaryDto> Settlements,
    int TotalCount,
    int PageNumber,
    int PageSize,
    SettlementSearchMetrics Metrics
);

public record SettlementSummaryDto(
    string SettlementBatchId,
    string MerchantId,
    string MerchantName,
    DateTime SettlementDate,
    decimal NetAmount,
    string Currency,
    string Status,
    int TransactionCount,
    DateTime CreatedAt
);

public record SettlementSearchMetrics(
    decimal TotalAmount,
    decimal TotalFees,
    decimal TotalNet,
    int TotalSettlements,
    Dictionary<string, int> StatusBreakdown,
    Dictionary<string, decimal> CurrencyBreakdown
);

// Get Merchant Settlement Schedule Query
public record GetMerchantSettlementScheduleQuery(
    string MerchantId
) : IQuery<GetMerchantSettlementScheduleResponse>;

public record GetMerchantSettlementScheduleResponse(
    string ScheduleId,
    string MerchantId,
    string Frequency,
    SettlementConfigReadDto Configuration,
    DateTime NextSettlementDate,
    DateTime LastSettlementDate,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

// Get Pending Settlements Query
public record GetPendingSettlementsQuery(
    DateTime? AsOfDate = null,
    string? MerchantId = null,
    string? Currency = null
) : IQuery<GetPendingSettlementsResponse>;

public record GetPendingSettlementsResponse(
    List<PendingSettlementDto> PendingSettlements,
    DateTime AsOfDate,
    decimal TotalPendingAmount,
    int TotalCount,
    Dictionary<string, decimal> CurrencyBreakdown
);

public record PendingSettlementDto(
    string MerchantId,
    string MerchantName,
    decimal PendingAmount,
    string Currency,
    int TransactionCount,
    DateTime OldestTransactionDate,
    DateTime NextScheduledSettlement
);

// Get Settlement Analytics Query
public record GetSettlementAnalyticsQuery(
    string? MerchantId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string GroupBy = "Day"
) : IQuery<GetSettlementAnalyticsResponse>;

public record GetSettlementAnalyticsResponse(
    List<SettlementAnalyticsDataPoint> DataPoints,
    SettlementAnalyticsSummary Summary,
    DateTime FromDate,
    DateTime ToDate,
    string GroupBy
);

public record SettlementAnalyticsDataPoint(
    DateTime Date,
    decimal TotalSettled,
    decimal TotalFees,
    decimal NetSettled,
    int SettlementCount,
    int MerchantCount,
    decimal AverageSettlement,
    Dictionary<string, decimal> StatusBreakdown
);

public record SettlementAnalyticsSummary(
    decimal TotalVolume,
    decimal TotalFees,
    decimal NetVolume,
    int TotalSettlements,
    decimal AverageSettlementSize,
    decimal SuccessRate,
    decimal GrowthRate,
    Dictionary<string, decimal> TopMerchantsByVolume
);

// Get Settlement Reconciliation Query
public record GetSettlementReconciliationQuery(
    DateTime ReconciliationDate,
    string? MerchantId = null,
    string? Currency = null
) : IQuery<GetSettlementReconciliationResponse>;

public record GetSettlementReconciliationResponse(
    DateTime ReconciliationDate,
    List<SettlementReconciliationItemDto> Items,
    SettlementReconciliationSummary Summary,
    DateTime GeneratedAt
);

public record SettlementReconciliationItemDto(
    string SettlementBatchId,
    string MerchantId,
    decimal SystemAmount,
    decimal BankAmount,
    decimal Variance,
    string Status,
    string? Notes
);

public record SettlementReconciliationSummary(
    decimal TotalSystemAmount,
    decimal TotalBankAmount,
    decimal TotalVariance,
    int TotalItems,
    int ReconciledItems,
    int VarianceItems,
    decimal ReconciliationRate
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record SettlementScheduleDto(
    string Frequency, // "daily", "weekly", "bi_weekly", "monthly", "manual"
    int? DayOfWeek = null, // 1-7 for weekly
    int? DayOfMonth = null, // 1-31 for monthly
    TimeSpan? TimeOfDay = null,
    decimal? MinimumAmount = null,
    bool? HoldWeekends = null
);

public record PayoutMethodDto(
    string Type, // "bank_transfer", "ach", "wire", "check", "digital_wallet"
    BankAccountPayoutDto? BankAccount = null,
    DigitalWalletPayoutDto? DigitalWallet = null,
    CheckPayoutDto? Check = null
);

public record PayoutMethodReadDto(
    string Type,
    BankAccountPayoutDto? BankAccount,
    DigitalWalletPayoutDto? DigitalWallet,
    CheckPayoutDto? Check
);

public record BankAccountPayoutDto(
    string BankName,
    string AccountNumber,
    string RoutingNumber,
    string AccountType, // "checking", "savings"
    string AccountHolderName,
    string? Swift = null,
    string? Iban = null
);

public record DigitalWalletPayoutDto(
    string Provider, // "paypal", "stripe_express", "wise"
    string WalletId,
    string? Email = null
);

public record CheckPayoutDto(
    string PayeeName,
    AddressDto MailingAddress
);

public record AddressDto(
    string Line1,
    string? Line2,
    string City,
    string State,
    string PostalCode,
    string Country
);

public record SettlementConfigDto(
    decimal? MinimumAmount = null,
    decimal? MaximumAmount = null,
    bool? HoldWeekends = null,
    bool? HoldHolidays = null,
    int? HoldDays = null,
    List<string>? ExcludedDays = null,
    PayoutMethodDto? DefaultPayoutMethod = null
);

public record SettlementConfigReadDto(
    decimal? MinimumAmount,
    decimal? MaximumAmount,
    bool? HoldWeekends,
    bool? HoldHolidays,
    int? HoldDays,
    List<string>? ExcludedDays,
    PayoutMethodReadDto? DefaultPayoutMethod
);

public record SettlementTransactionDto(
    string TransactionId,
    string Type, // "payment", "refund", "chargeback"
    decimal GrossAmount,
    decimal FeeAmount,
    decimal NetAmount,
    string Currency,
    DateTime TransactionDate,
    string Status
);

public record SettlementFeeDto(
    string FeeType, // "processing_fee", "transaction_fee", "settlement_fee"
    decimal Amount,
    decimal Rate,
    string Currency,
    string Description
);

public record SettlementPayoutDto(
    string PayoutId,
    string PayoutReference,
    PayoutMethodReadDto PayoutMethod,
    decimal Amount,
    string Currency,
    DateTime InitiatedAt,
    DateTime? CompletedAt,
    string Status,
    string? FailureReason
);

public enum SettlementFrequency
{
    Daily,
    Weekly,
    BiWeekly,
    Monthly,
    Manual
}

public enum SettlementStatus
{
    Pending,
    Processing,
    Completed,
    Failed,
    Cancelled,
    OnHold
}
