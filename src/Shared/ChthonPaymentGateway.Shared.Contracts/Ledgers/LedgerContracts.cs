using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Ledgers;

// ============================================================================
// LEDGER COMMAND CONTRACTS
// ============================================================================

// Create Ledger Entry Command
public record CreateLedgerEntryCommand(
    string TransactionId,
    string AccountingDate,
    List<LedgerLineItemDto> LineItems,
    string Reference,
    string Description,
    string? SourceSystem = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateLedgerEntryResponse>;

public record CreateLedgerEntryResponse(
    string LedgerEntryId,
    string TransactionId,
    decimal TotalDebits,
    decimal TotalCredits,
    string Status,
    DateTime CreatedAt,
    List<string> LineItemIds
);

// Reverse Ledger Entry Command
public record ReverseLedgerEntryCommand(
    string OriginalLedgerEntryId,
    string ReversalReason,
    string? ReversalDescription = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<ReverseLedgerEntryResponse>;

public record ReverseLedgerEntryResponse(
    string ReversalLedgerEntryId,
    string OriginalLedgerEntryId,
    decimal TotalReversedAmount,
    DateTime ReversalDate,
    string Status
);

// Adjust Ledger Entry Command (for corrections)
public record AdjustLedgerEntryCommand(
    string OriginalLedgerEntryId,
    List<LedgerAdjustmentDto> Adjustments,
    string AdjustmentReason,
    string? AdjustmentDescription = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<AdjustLedgerEntryResponse>;

public record AdjustLedgerEntryResponse(
    string AdjustmentLedgerEntryId,
    string OriginalLedgerEntryId,
    decimal TotalAdjustmentAmount,
    DateTime AdjustmentDate,
    string Status
);

// Create Account Command
public record CreateAccountCommand(
    string AccountCode,
    string AccountName,
    string AccountType, // "asset", "liability", "equity", "revenue", "expense"
    string? ParentAccountCode = null,
    string Currency = "USD",
    bool IsActive = true,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateAccountResponse>;

public record CreateAccountResponse(
    string AccountId,
    string AccountCode,
    string AccountName,
    string AccountType,
    string Currency,
    DateTime CreatedAt
);

// Update Account Command
public record UpdateAccountCommand(
    string AccountId,
    string? AccountName = null,
    bool? IsActive = null,
    string? ParentAccountCode = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateAccountResponse>;

public record UpdateAccountResponse(
    string AccountId,
    string AccountCode,
    string AccountName,
    bool IsActive,
    DateTime UpdatedAt
);

// Close Accounting Period Command
public record CloseAccountingPeriodCommand(
    DateTime PeriodEndDate,
    string PeriodType, // "daily", "monthly", "quarterly", "yearly"
    List<string>? AccountCodes = null, // null means all accounts
    Dictionary<string, string> Metadata = null!
) : ICommand<CloseAccountingPeriodResponse>;

public record CloseAccountingPeriodResponse(
    string PeriodCloseId,
    DateTime PeriodEndDate,
    string PeriodType,
    int EntriesProcessed,
    Dictionary<string, decimal> AccountBalances,
    DateTime ClosedAt,
    string Status
);

// ============================================================================
// LEDGER QUERY CONTRACTS
// ============================================================================

// Get Account Balance Query
public record GetAccountBalanceQuery(
    string AccountCode,
    DateTime? AsOfDate = null,
    string? Currency = null
) : IQuery<GetAccountBalanceResponse>;

public record GetAccountBalanceResponse(
    string AccountCode,
    string AccountName,
    string AccountType,
    decimal DebitBalance,
    decimal CreditBalance,
    decimal NetBalance,
    string Currency,
    DateTime AsOfDate,
    DateTime LastTransactionDate
);

// Get Trial Balance Query
public record GetTrialBalanceQuery(
    DateTime AsOfDate,
    string? AccountType = null,
    bool IncludeZeroBalances = false
) : IQuery<GetTrialBalanceResponse>;

public record GetTrialBalanceResponse(
    DateTime AsOfDate,
    List<TrialBalanceLineDto> AccountBalances,
    decimal TotalDebits,
    decimal TotalCredits,
    bool IsBalanced,
    DateTime GeneratedAt
);

public record TrialBalanceLineDto(
    string AccountCode,
    string AccountName,
    string AccountType,
    decimal DebitBalance,
    decimal CreditBalance,
    decimal NetBalance,
    string Currency
);

// Get Ledger Entry Query
public record GetLedgerEntryQuery(
    string LedgerEntryId
) : IQuery<GetLedgerEntryResponse>;

public record GetLedgerEntryResponse(
    string LedgerEntryId,
    string TransactionId,
    DateTime AccountingDate,
    List<LedgerLineItemReadDto> LineItems,
    string Reference,
    string Description,
    string Status,
    decimal TotalDebits,
    decimal TotalCredits,
    string? SourceSystem,
    DateTime CreatedAt,
    Dictionary<string, string> Metadata
);

// Search Ledger Entries Query
public record SearchLedgerEntriesQuery(
    string? AccountCode = null,
    string? TransactionId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? Reference = null,
    string? Status = null,
    decimal? MinAmount = null,
    decimal? MaxAmount = null,
    int PageNumber = 1,
    int PageSize = 50
) : IQuery<SearchLedgerEntriesResponse>;

public record SearchLedgerEntriesResponse(
    List<LedgerEntrySummaryDto> Entries,
    int TotalCount,
    int PageNumber,
    int PageSize,
    LedgerSearchMetrics Metrics
);

public record LedgerEntrySummaryDto(
    string LedgerEntryId,
    string TransactionId,
    DateTime AccountingDate,
    string Reference,
    string Description,
    decimal TotalDebits,
    decimal TotalCredits,
    string Status,
    DateTime CreatedAt
);

public record LedgerSearchMetrics(
    decimal TotalDebits,
    decimal TotalCredits,
    decimal NetAmount,
    int TotalEntries,
    Dictionary<string, int> StatusBreakdown,
    Dictionary<string, decimal> AccountBreakdown
);

// Get Account Statement Query
public record GetAccountStatementQuery(
    string AccountCode,
    DateTime FromDate,
    DateTime ToDate,
    int PageNumber = 1,
    int PageSize = 100
) : IQuery<GetAccountStatementResponse>;

public record GetAccountStatementResponse(
    string AccountCode,
    string AccountName,
    DateTime FromDate,
    DateTime ToDate,
    decimal OpeningBalance,
    decimal ClosingBalance,
    List<AccountStatementLineDto> Transactions,
    AccountStatementSummary Summary,
    int PageNumber,
    int PageSize,
    int TotalCount
);

public record AccountStatementLineDto(
    string LedgerEntryId,
    DateTime AccountingDate,
    string Reference,
    string Description,
    decimal DebitAmount,
    decimal CreditAmount,
    decimal RunningBalance,
    string CounterpartyAccount
);

public record AccountStatementSummary(
    decimal TotalDebits,
    decimal TotalCredits,
    decimal NetChange,
    int TransactionCount,
    decimal AverageTransactionSize
);

// Get General Ledger Report Query
public record GetGeneralLedgerReportQuery(
    DateTime FromDate,
    DateTime ToDate,
    List<string>? AccountCodes = null,
    string? AccountType = null,
    bool IncludeReversals = true
) : IQuery<GetGeneralLedgerReportResponse>;

public record GetGeneralLedgerReportResponse(
    DateTime FromDate,
    DateTime ToDate,
    List<GeneralLedgerAccountDto> Accounts,
    GeneralLedgerSummary Summary,
    DateTime GeneratedAt
);

public record GeneralLedgerAccountDto(
    string AccountCode,
    string AccountName,
    string AccountType,
    decimal OpeningBalance,
    List<GeneralLedgerTransactionDto> Transactions,
    decimal ClosingBalance,
    decimal PeriodDebits,
    decimal PeriodCredits
);

public record GeneralLedgerTransactionDto(
    string LedgerEntryId,
    DateTime AccountingDate,
    string Reference,
    string Description,
    decimal DebitAmount,
    decimal CreditAmount,
    decimal RunningBalance
);

public record GeneralLedgerSummary(
    decimal TotalOpeningBalance,
    decimal TotalClosingBalance,
    decimal TotalDebits,
    decimal TotalCredits,
    decimal NetChange,
    int TotalTransactions,
    Dictionary<string, decimal> AccountTypeBalances
);

// Get Ledger Analytics Query
public record GetLedgerAnalyticsQuery(
    DateTime FromDate,
    DateTime ToDate,
    string? AccountType = null,
    string GroupBy = "Day" // "Day", "Week", "Month"
) : IQuery<GetLedgerAnalyticsResponse>;

public record GetLedgerAnalyticsResponse(
    List<LedgerAnalyticsDataPoint> DataPoints,
    LedgerAnalyticsSummary Summary,
    DateTime FromDate,
    DateTime ToDate,
    string GroupBy
);

public record LedgerAnalyticsDataPoint(
    DateTime Date,
    decimal TotalDebits,
    decimal TotalCredits,
    decimal NetAmount,
    int EntryCount,
    Dictionary<string, decimal> AccountTypeBreakdown
);

public record LedgerAnalyticsSummary(
    decimal TotalVolume,
    decimal NetAmount,
    int TotalEntries,
    decimal AverageEntrySize,
    decimal VolumeGrowthRate,
    Dictionary<string, decimal> TopAccountsByVolume
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record LedgerLineItemDto(
    string AccountCode,
    string EntryType, // "debit" or "credit"
    decimal Amount,
    string Currency,
    string? Description = null,
    string? Reference = null,
    Dictionary<string, string> Metadata = null!
);

public record LedgerLineItemReadDto(
    string LineItemId,
    string AccountCode,
    string AccountName,
    string EntryType,
    decimal Amount,
    string Currency,
    string? Description,
    string? Reference,
    Dictionary<string, string> Metadata
);

public record LedgerAdjustmentDto(
    string AccountCode,
    string AdjustmentType, // "debit" or "credit"
    decimal AdjustmentAmount,
    string Currency,
    string? Description = null
);

public record AccountDto(
    string AccountId,
    string AccountCode,
    string AccountName,
    string AccountType,
    string? ParentAccountCode,
    string Currency,
    bool IsActive,
    decimal CurrentBalance,
    DateTime CreatedAt,
    DateTime? LastTransactionDate,
    Dictionary<string, string> Metadata
);

public record AccountHierarchyDto(
    string AccountCode,
    string AccountName,
    string AccountType,
    decimal Balance,
    List<AccountHierarchyDto> SubAccounts
);

public record ReconciliationReportDto(
    DateTime ReconciliationDate,
    string AccountCode,
    decimal SystemBalance,
    decimal ExternalBalance,
    decimal Variance,
    List<ReconciliationItemDto> UnreconciledItems,
    string Status
);

public record ReconciliationItemDto(
    string TransactionId,
    DateTime TransactionDate,
    decimal Amount,
    string Description,
    string Status,
    string? ExternalReference
);
