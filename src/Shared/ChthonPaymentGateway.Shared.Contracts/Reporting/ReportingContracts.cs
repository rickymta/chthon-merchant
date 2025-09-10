using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Reporting;

// ============================================================================
// REPORTING COMMAND CONTRACTS
// ============================================================================

// Generate Report Command
public record GenerateReportCommand(
    string ReportId,
    string ReportType, // "transaction_summary", "merchant_performance", "settlement_report", "dispute_analysis"
    string ReportName,
    ReportParametersDto Parameters,
    string Format = "json", // "json", "csv", "pdf", "excel"
    ReportDeliveryDto? Delivery = null,
    bool SaveToHistory = true,
    Dictionary<string, string> Metadata = null!
) : ICommand<GenerateReportResponse>;

public record GenerateReportResponse(
    string ReportId,
    string ReportType,
    string Status,
    DateTime GenerationStarted,
    DateTime? EstimatedCompletion,
    string? DownloadUrl
);

// Schedule Recurring Report Command
public record ScheduleRecurringReportCommand(
    string ScheduleId,
    string ReportType,
    string ReportName,
    ReportParametersDto Parameters,
    RecurrenceConfigDto Recurrence,
    string Format = "json",
    ReportDeliveryDto? Delivery = null,
    bool IsActive = true,
    Dictionary<string, string> Metadata = null!
) : ICommand<ScheduleRecurringReportResponse>;

public record ScheduleRecurringReportResponse(
    string ScheduleId,
    string ReportType,
    DateTime NextExecution,
    bool IsActive,
    DateTime CreatedAt
);

// Update Report Schedule Command
public record UpdateReportScheduleCommand(
    string ScheduleId,
    string? ReportName = null,
    ReportParametersDto? Parameters = null,
    RecurrenceConfigDto? Recurrence = null,
    string? Format = null,
    ReportDeliveryDto? Delivery = null,
    bool? IsActive = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateReportScheduleResponse>;

public record UpdateReportScheduleResponse(
    string ScheduleId,
    DateTime NextExecution,
    bool IsActive,
    DateTime UpdatedAt
);

// Create Custom Report Template Command
public record CreateCustomReportTemplateCommand(
    string TemplateId,
    string TemplateName,
    string Description,
    string Category,
    ReportTemplateConfigDto Configuration,
    List<ReportFieldDto> Fields,
    List<ReportFilterDto> DefaultFilters,
    bool IsPublic = false,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateCustomReportTemplateResponse>;

public record CreateCustomReportTemplateResponse(
    string TemplateId,
    string TemplateName,
    string Category,
    DateTime CreatedAt
);

// Update Custom Report Template Command
public record UpdateCustomReportTemplateCommand(
    string TemplateId,
    string? TemplateName = null,
    string? Description = null,
    string? Category = null,
    ReportTemplateConfigDto? Configuration = null,
    List<ReportFieldDto>? Fields = null,
    List<ReportFilterDto>? DefaultFilters = null,
    bool? IsPublic = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateCustomReportTemplateResponse>;

public record UpdateCustomReportTemplateResponse(
    string TemplateId,
    string TemplateName,
    DateTime UpdatedAt
);

// Export Report Data Command
public record ExportReportDataCommand(
    string ExportId,
    string ReportId,
    string Format, // "csv", "excel", "pdf", "json"
    ExportOptionsDto? Options = null,
    ReportDeliveryDto? Delivery = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<ExportReportDataResponse>;

public record ExportReportDataResponse(
    string ExportId,
    string ReportId,
    string Format,
    string Status,
    DateTime ExportStarted,
    string? DownloadUrl
);

// Delete Report Command
public record DeleteReportCommand(
    string ReportId,
    string DeletionReason,
    Dictionary<string, string> Metadata = null!
) : ICommand<DeleteReportResponse>;

public record DeleteReportResponse(
    string ReportId,
    DateTime DeletedAt,
    string DeletionReason
);

// ============================================================================
// REPORTING QUERY CONTRACTS
// ============================================================================

// Get Report Query
public record GetReportQuery(
    string ReportId
) : IQuery<GetReportResponse>;

public record GetReportResponse(
    string ReportId,
    string ReportType,
    string ReportName,
    string Status, // "pending", "generating", "completed", "failed", "expired"
    ReportParametersReadDto Parameters,
    ReportDataDto? Data,
    string Format,
    DateTime GeneratedAt,
    DateTime? CompletedAt,
    string? DownloadUrl,
    DateTime? ExpiresAt,
    string? ErrorMessage,
    ReportMetricsDto Metrics,
    Dictionary<string, string> Metadata
);

// Search Reports Query
public record SearchReportsQuery(
    string? ReportType = null,
    string? Status = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? CreatedBy = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<SearchReportsResponse>;

public record SearchReportsResponse(
    List<ReportSummaryDto> Reports,
    int TotalCount,
    int PageNumber,
    int PageSize,
    ReportSearchMetrics Metrics
);

public record ReportSummaryDto(
    string ReportId,
    string ReportType,
    string ReportName,
    string Status,
    string Format,
    DateTime GeneratedAt,
    DateTime? CompletedAt,
    string? CreatedBy,
    long? FileSizeBytes
);

public record ReportSearchMetrics(
    int TotalReports,
    Dictionary<string, int> StatusBreakdown,
    Dictionary<string, int> TypeBreakdown,
    Dictionary<string, int> FormatBreakdown,
    long TotalStorageUsed
);

// Get Report Templates Query
public record GetReportTemplatesQuery(
    string? Category = null,
    bool? IsPublic = null,
    string? CreatedBy = null
) : IQuery<GetReportTemplatesResponse>;

public record GetReportTemplatesResponse(
    List<ReportTemplateDto> Templates,
    int TotalCount
);

public record ReportTemplateDto(
    string TemplateId,
    string TemplateName,
    string Description,
    string Category,
    ReportTemplateConfigReadDto Configuration,
    List<ReportFieldReadDto> Fields,
    List<ReportFilterReadDto> DefaultFilters,
    bool IsPublic,
    string? CreatedBy,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    int UsageCount,
    Dictionary<string, string> Metadata
);

// Get Scheduled Reports Query
public record GetScheduledReportsQuery(
    bool? IsActive = null,
    string? ReportType = null,
    string? CreatedBy = null
) : IQuery<GetScheduledReportsResponse>;

public record GetScheduledReportsResponse(
    List<ScheduledReportDto> ScheduledReports,
    int TotalCount,
    int ActiveCount
);

public record ScheduledReportDto(
    string ScheduleId,
    string ReportType,
    string ReportName,
    ReportParametersReadDto Parameters,
    RecurrenceConfigReadDto Recurrence,
    string Format,
    ReportDeliveryReadDto? Delivery,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastExecution,
    DateTime? NextExecution,
    string? LastExecutionStatus,
    int ExecutionCount,
    Dictionary<string, string> Metadata
);

// Get Transaction Report Query
public record GetTransactionReportQuery(
    string? MerchantId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? Status = null,
    string? PaymentMethod = null,
    string? Currency = null,
    decimal? MinAmount = null,
    decimal? MaxAmount = null,
    string GroupBy = "Day",
    List<string>? IncludeFields = null
) : IQuery<GetTransactionReportResponse>;

public record GetTransactionReportResponse(
    TransactionReportSummary Summary,
    List<TransactionReportDataPoint> DataPoints,
    List<TransactionReportDetail> Transactions,
    DateTime FromDate,
    DateTime ToDate,
    string GroupBy
);

public record TransactionReportSummary(
    int TotalTransactions,
    decimal TotalVolume,
    decimal SuccessRate,
    decimal RefundRate,
    decimal AverageTransactionSize,
    Dictionary<string, decimal> CurrencyBreakdown,
    Dictionary<string, int> PaymentMethodBreakdown,
    Dictionary<string, int> StatusBreakdown
);

public record TransactionReportDataPoint(
    DateTime Date,
    int TransactionCount,
    decimal Volume,
    int SuccessfulTransactions,
    int FailedTransactions,
    int RefundedTransactions,
    decimal SuccessRate,
    decimal RefundRate
);

public record TransactionReportDetail(
    string TransactionId,
    string MerchantId,
    string MerchantName,
    DateTime TransactionDate,
    decimal Amount,
    string Currency,
    string Status,
    string PaymentMethod,
    string? ReferenceNumber,
    Dictionary<string, object> AdditionalData
);

// Get Settlement Report Query
public record GetSettlementReportQuery(
    string? MerchantId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? Status = null,
    string? Currency = null
) : IQuery<GetSettlementReportResponse>;

public record GetSettlementReportResponse(
    SettlementReportSummary Summary,
    List<SettlementReportDetail> Settlements,
    DateTime FromDate,
    DateTime ToDate
);

public record SettlementReportSummary(
    int TotalSettlements,
    decimal TotalGrossAmount,
    decimal TotalFeesAmount,
    decimal TotalNetAmount,
    decimal AverageSettlementSize,
    Dictionary<string, decimal> CurrencyBreakdown,
    Dictionary<string, int> StatusBreakdown
);

public record SettlementReportDetail(
    string SettlementBatchId,
    string MerchantId,
    string MerchantName,
    DateTime SettlementDate,
    decimal GrossAmount,
    decimal FeesAmount,
    decimal NetAmount,
    string Currency,
    string Status,
    int TransactionCount,
    DateTime? PayoutDate
);

// Get Merchant Performance Report Query
public record GetMerchantPerformanceReportQuery(
    string? MerchantId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string GroupBy = "Month",
    List<string>? Metrics = null
) : IQuery<GetMerchantPerformanceReportResponse>;

public record GetMerchantPerformanceReportResponse(
    List<MerchantPerformanceDto> MerchantPerformance,
    MerchantPerformanceAggregates Aggregates,
    DateTime FromDate,
    DateTime ToDate,
    string GroupBy
);

public record MerchantPerformanceDto(
    string MerchantId,
    string MerchantName,
    string Category,
    DateTime Period,
    decimal TotalVolume,
    int TransactionCount,
    decimal SuccessRate,
    decimal RefundRate,
    decimal ChargebackRate,
    decimal AverageTransactionSize,
    int DisputeCount,
    decimal NetRevenue
);

public record MerchantPerformanceAggregates(
    decimal TotalVolume,
    int TotalTransactions,
    decimal OverallSuccessRate,
    decimal OverallRefundRate,
    decimal OverallChargebackRate,
    Dictionary<string, decimal> TopPerformers,
    Dictionary<string, decimal> CategoryBreakdown
);

// Get Financial Report Query
public record GetFinancialReportQuery(
    DateTime FromDate,
    DateTime ToDate,
    string ReportType = "profit_loss", // "profit_loss", "balance_sheet", "cash_flow"
    string? Currency = null,
    bool IncludeProjections = false
) : IQuery<GetFinancialReportResponse>;

public record GetFinancialReportResponse(
    string ReportType,
    DateTime FromDate,
    DateTime ToDate,
    FinancialReportData ReportData,
    DateTime GeneratedAt
);

public record FinancialReportData(
    Dictionary<string, decimal> Revenue,
    Dictionary<string, decimal> Expenses,
    Dictionary<string, decimal> Assets,
    Dictionary<string, decimal> Liabilities,
    Dictionary<string, decimal> Equity,
    Dictionary<string, decimal> CashFlow,
    FinancialMetrics Metrics
);

public record FinancialMetrics(
    decimal GrossRevenue,
    decimal NetRevenue,
    decimal GrossProfit,
    decimal NetProfit,
    decimal ProfitMargin,
    decimal RevenueGrowth,
    decimal OperatingCashFlow
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record ReportParametersDto(
    DateTime FromDate,
    DateTime ToDate,
    string? MerchantId = null,
    string? Currency = null,
    List<string>? IncludeFields = null,
    List<ReportFilterDto>? Filters = null,
    ReportGroupingDto? Grouping = null,
    ReportSortingDto? Sorting = null,
    int? MaxRecords = null
);

public record ReportParametersReadDto(
    DateTime FromDate,
    DateTime ToDate,
    string? MerchantId,
    string? Currency,
    List<string>? IncludeFields,
    List<ReportFilterReadDto>? Filters,
    ReportGroupingDto? Grouping,
    ReportSortingDto? Sorting,
    int? MaxRecords
);

public record ReportDeliveryDto(
    string DeliveryMethod, // "email", "ftp", "webhook", "s3"
    Dictionary<string, string> DeliveryOptions, // email addresses, webhook URLs, etc.
    bool SendOnCompletion = true,
    bool SendOnFailure = false
);

public record ReportDeliveryReadDto(
    string DeliveryMethod,
    Dictionary<string, string> DeliveryOptions,
    bool SendOnCompletion,
    bool SendOnFailure
);

public record RecurrenceConfigDto(
    string Frequency, // "daily", "weekly", "monthly", "quarterly", "yearly"
    int Interval = 1, // every N frequency units
    List<int>? DaysOfWeek = null, // 0-6, Sunday=0
    int? DayOfMonth = null, // 1-31
    TimeSpan? TimeOfDay = null,
    DateTime? EndDate = null
);

public record RecurrenceConfigReadDto(
    string Frequency,
    int Interval,
    List<int>? DaysOfWeek,
    int? DayOfMonth,
    TimeSpan? TimeOfDay,
    DateTime? EndDate
);

public record ReportTemplateConfigDto(
    string DataSource, // "transactions", "settlements", "merchants", "custom_query"
    string? CustomQuery = null,
    List<string>? DefaultFields = null,
    ReportFormattingDto? Formatting = null,
    Dictionary<string, object> Options = null!
);

public record ReportTemplateConfigReadDto(
    string DataSource,
    string? CustomQuery,
    List<string>? DefaultFields,
    ReportFormattingDto? Formatting,
    Dictionary<string, object> Options
);

public record ReportFieldDto(
    string FieldName,
    string DisplayName,
    string DataType, // "string", "number", "date", "boolean", "currency"
    bool IsRequired = false,
    string? AggregationType = null, // "sum", "avg", "count", "min", "max"
    ReportFieldFormattingDto? Formatting = null
);

public record ReportFieldReadDto(
    string FieldName,
    string DisplayName,
    string DataType,
    bool IsRequired,
    string? AggregationType,
    ReportFieldFormattingDto? Formatting
);

public record ReportFieldFormattingDto(
    string? NumberFormat = null, // "currency", "percentage", "decimal"
    string? DateFormat = null, // "yyyy-MM-dd", "MM/dd/yyyy"
    int? DecimalPlaces = null,
    string? CurrencySymbol = null
);

public record ReportFilterDto(
    string FieldName,
    string Operator, // "equals", "not_equals", "greater_than", "less_than", "contains", "in"
    object Value,
    string? DisplayName = null
);

public record ReportFilterReadDto(
    string FieldName,
    string Operator,
    object Value,
    string? DisplayName
);

public record ReportGroupingDto(
    List<string> GroupByFields,
    List<ReportAggregationDto> Aggregations
);

public record ReportAggregationDto(
    string FieldName,
    string AggregationType, // "sum", "avg", "count", "min", "max"
    string? DisplayName = null
);

public record ReportSortingDto(
    List<ReportSortFieldDto> SortFields
);

public record ReportSortFieldDto(
    string FieldName,
    string Direction = "asc" // "asc", "desc"
);

public record ReportFormattingDto(
    string? Title = null,
    string? Subtitle = null,
    string? HeaderColor = null,
    string? FontFamily = null,
    bool IncludeCharts = false,
    Dictionary<string, object> ChartOptions = null!
);

public record ExportOptionsDto(
    bool IncludeHeaders = true,
    string? Delimiter = null, // for CSV exports
    string? DateFormat = null,
    string? NumberFormat = null,
    Dictionary<string, object> FormatOptions = null!
);

public record ReportDataDto(
    List<Dictionary<string, object>> Rows,
    List<ReportColumnDto> Columns,
    ReportMetricsDto Metrics,
    List<ReportChartDto>? Charts = null
);

public record ReportColumnDto(
    string Name,
    string DisplayName,
    string DataType,
    ReportFieldFormattingDto? Formatting
);

public record ReportMetricsDto(
    int TotalRows,
    DateTime GenerationTime,
    TimeSpan ProcessingDuration,
    long FileSizeBytes,
    Dictionary<string, object> SummaryMetrics
);

public record ReportChartDto(
    string ChartId,
    string Title,
    string ChartType, // "line", "bar", "pie", "area"
    List<ReportChartDataPoint> DataPoints,
    Dictionary<string, object> Configuration
);

public record ReportChartDataPoint(
    string Label,
    decimal Value,
    Dictionary<string, object>? Metadata = null
);

public enum ReportStatus
{
    Pending,
    Generating,
    Completed,
    Failed,
    Expired
}

public enum ReportFormat
{
    Json,
    Csv,
    Excel,
    Pdf
}
