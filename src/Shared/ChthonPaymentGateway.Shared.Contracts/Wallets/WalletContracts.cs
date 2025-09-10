using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Wallets;

// ============================================================================
// WALLET COMMAND CONTRACTS
// ============================================================================

// Create Wallet Command
public record CreateWalletCommand(
    string WalletId,
    string OwnerId,
    string OwnerType, // "merchant", "customer", "platform"
    string Currency,
    WalletConfigDto Configuration,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateWalletResponse>;

public record CreateWalletResponse(
    string WalletId,
    string Status,
    decimal InitialBalance,
    string Currency,
    DateTime CreatedAt
);

// Add Funds Command
public record AddFundsCommand(
    string WalletId,
    decimal Amount,
    string Currency,
    string Source, // "bank_transfer", "card", "crypto", "internal_transfer"
    string Reference,
    string? Description = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<AddFundsResponse>;

public record AddFundsResponse(
    string TransactionId,
    string WalletId,
    decimal Amount,
    string Currency,
    decimal NewBalance,
    string Status,
    DateTime ProcessedAt
);

// Withdraw Funds Command
public record WithdrawFundsCommand(
    string WalletId,
    decimal Amount,
    string Currency,
    string Destination, // "bank_transfer", "card", "crypto", "external_wallet"
    WithdrawalDestinationDto DestinationDetails,
    string? Description = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<WithdrawFundsResponse>;

public record WithdrawFundsResponse(
    string TransactionId,
    string WalletId,
    decimal Amount,
    string Currency,
    decimal NewBalance,
    string Status,
    DateTime ProcessedAt,
    string? EstimatedArrival
);

// Transfer Funds Command
public record TransferFundsCommand(
    string FromWalletId,
    string ToWalletId,
    decimal Amount,
    string Currency,
    string? Description = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<TransferFundsResponse>;

public record TransferFundsResponse(
    string TransactionId,
    string FromWalletId,
    string ToWalletId,
    decimal Amount,
    string Currency,
    decimal FromNewBalance,
    decimal ToNewBalance,
    string Status,
    DateTime ProcessedAt
);

// Reserve Funds Command
public record ReserveFundsCommand(
    string WalletId,
    decimal Amount,
    string Currency,
    string ReservationReference,
    DateTime? ExpiresAt = null,
    string? Description = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<ReserveFundsResponse>;

public record ReserveFundsResponse(
    string ReservationId,
    string WalletId,
    decimal ReservedAmount,
    string Currency,
    decimal AvailableBalance,
    DateTime ExpiresAt,
    string Status
);

// Release Reserved Funds Command
public record ReleaseReservedFundsCommand(
    string ReservationId,
    bool CaptureAmount = false,
    decimal? CaptureAmountValue = null
) : ICommand<ReleaseReservedFundsResponse>;

public record ReleaseReservedFundsResponse(
    string ReservationId,
    string WalletId,
    decimal ReleasedAmount,
    decimal? CapturedAmount,
    string Currency,
    decimal NewAvailableBalance,
    DateTime ReleasedAt
);

// Freeze Wallet Command
public record FreezeWalletCommand(
    string WalletId,
    string Reason,
    DateTime? FreezeUntil = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<FreezeWalletResponse>;

public record FreezeWalletResponse(
    string WalletId,
    string Status,
    DateTime FrozenAt,
    DateTime? FreezeUntil,
    string Reason
);

// Unfreeze Wallet Command
public record UnfreezeWalletCommand(
    string WalletId,
    string Reason,
    Dictionary<string, string> Metadata = null!
) : ICommand<UnfreezeWalletResponse>;

public record UnfreezeWalletResponse(
    string WalletId,
    string Status,
    DateTime UnfrozenAt,
    string Reason
);

// ============================================================================
// WALLET QUERY CONTRACTS
// ============================================================================

// Get Wallet Balance Query
public record GetWalletBalanceQuery(
    string WalletId
) : IQuery<GetWalletBalanceResponse>;

public record GetWalletBalanceResponse(
    string WalletId,
    decimal AvailableBalance,
    decimal ReservedBalance,
    decimal TotalBalance,
    string Currency,
    DateTime LastUpdated,
    List<ReservationSummaryDto> ActiveReservations
);

// Get Wallet Details Query
public record GetWalletDetailsQuery(
    string WalletId
) : IQuery<GetWalletDetailsResponse>;

public record GetWalletDetailsResponse(
    string WalletId,
    string OwnerId,
    string OwnerType,
    string Status,
    decimal AvailableBalance,
    decimal ReservedBalance,
    decimal TotalBalance,
    string Currency,
    WalletConfigReadDto Configuration,
    List<WalletLimitDto> Limits,
    DateTime CreatedAt,
    DateTime? LastTransactionAt,
    Dictionary<string, string> Metadata
);

// Get Wallet Transactions Query
public record GetWalletTransactionsQuery(
    string WalletId,
    string? TransactionType = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<GetWalletTransactionsResponse>;

public record GetWalletTransactionsResponse(
    string WalletId,
    List<WalletTransactionDto> Transactions,
    int TotalCount,
    int PageNumber,
    int PageSize,
    WalletTransactionMetrics Metrics
);

public record WalletTransactionDto(
    string TransactionId,
    string Type, // "credit", "debit", "transfer_in", "transfer_out", "reservation", "release"
    decimal Amount,
    string Currency,
    decimal BalanceAfter,
    string Status,
    string? Description,
    string? Reference,
    DateTime CreatedAt,
    DateTime? ProcessedAt,
    Dictionary<string, object> Details
);

public record WalletTransactionMetrics(
    decimal TotalCredits,
    decimal TotalDebits,
    decimal NetAmount,
    int CreditCount,
    int DebitCount,
    decimal AverageTransaction
);

// Search Wallets Query
public record SearchWalletsQuery(
    string? OwnerId = null,
    string? OwnerType = null,
    string? Status = null,
    string? Currency = null,
    decimal? MinBalance = null,
    decimal? MaxBalance = null,
    DateTime? CreatedAfter = null,
    DateTime? CreatedBefore = null,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<SearchWalletsResponse>;

public record SearchWalletsResponse(
    List<WalletSummaryDto> Wallets,
    int TotalCount,
    int PageNumber,
    int PageSize,
    WalletSearchMetrics Metrics
);

public record WalletSummaryDto(
    string WalletId,
    string OwnerId,
    string OwnerType,
    string Status,
    decimal TotalBalance,
    string Currency,
    DateTime CreatedAt,
    DateTime? LastTransactionAt
);

public record WalletSearchMetrics(
    int TotalWallets,
    decimal TotalValue,
    Dictionary<string, int> StatusBreakdown,
    Dictionary<string, decimal> CurrencyBreakdown,
    Dictionary<string, int> OwnerTypeBreakdown
);

// Get Wallet Analytics Query
public record GetWalletAnalyticsQuery(
    string? OwnerId = null,
    string? Currency = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string GroupBy = "Day"
) : IQuery<GetWalletAnalyticsResponse>;

public record GetWalletAnalyticsResponse(
    List<WalletAnalyticsDataPoint> DataPoints,
    WalletAnalyticsSummary Summary,
    DateTime FromDate,
    DateTime ToDate,
    string GroupBy
);

public record WalletAnalyticsDataPoint(
    DateTime Date,
    decimal TotalCredits,
    decimal TotalDebits,
    decimal NetFlow,
    int TransactionCount,
    decimal AverageBalance,
    int ActiveWallets
);

public record WalletAnalyticsSummary(
    decimal TotalVolume,
    decimal NetFlow,
    int TotalTransactions,
    decimal AverageTransactionSize,
    int ActiveWallets,
    decimal GrowthRate
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record WalletConfigDto(
    List<string> AllowedCurrencies,
    decimal? DailyLimit = null,
    decimal? MonthlyLimit = null,
    decimal? MaxBalance = null,
    bool AutoReserveEnabled = false,
    bool MultiCurrencyEnabled = false,
    Dictionary<string, object> Features = null!,
    Dictionary<string, string> Settings = null!
);

public record WalletConfigReadDto(
    List<string> AllowedCurrencies,
    decimal? DailyLimit,
    decimal? MonthlyLimit,
    decimal? MaxBalance,
    bool AutoReserveEnabled,
    bool MultiCurrencyEnabled,
    Dictionary<string, object> Features,
    Dictionary<string, string> Settings
);

public record WithdrawalDestinationDto(
    string Type, // "bank_account", "card", "crypto_wallet", "external_wallet"
    BankAccountDto? BankAccount = null,
    CardDestinationDto? Card = null,
    CryptoWalletDto? CryptoWallet = null,
    ExternalWalletDto? ExternalWallet = null
);

public record BankAccountDto(
    string BankName,
    string AccountNumber,
    string RoutingNumber,
    string AccountHolderName,
    string? Swift = null,
    string? Iban = null
);

public record CardDestinationDto(
    string Last4,
    string Brand,
    string CardholderName
);

public record CryptoWalletDto(
    string Currency,
    string Address,
    string Network
);

public record ExternalWalletDto(
    string Provider,
    string WalletId,
    string? Email = null
);

public record ReservationSummaryDto(
    string ReservationId,
    decimal Amount,
    string Currency,
    string Reference,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    string Status
);

public record WalletLimitDto(
    string LimitType, // "daily", "monthly", "transaction", "balance"
    decimal Limit,
    decimal Used,
    decimal Remaining,
    DateTime ResetDate,
    string Currency
);
