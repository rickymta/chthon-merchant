using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Analytics;

// ============================================================================
// ANALYTICS COMMAND CONTRACTS
// ============================================================================

// Track Event Command
public record TrackEventCommand(
    string EventId,
    string EventType, // "payment_processed", "user_registered", "transaction_completed", etc.
    string? UserId = null,
    string? SessionId = null,
    string? MerchantId = null,
    Dictionary<string, object> Properties = null!,
    DateTime? Timestamp = null,
    string? Source = null, // "web", "mobile", "api"
    Dictionary<string, string> Metadata = null!
) : ICommand<TrackEventResponse>;

public record TrackEventResponse(
    string EventId,
    DateTime TrackedAt,
    string Status
);

// Create Custom Metric Command
public record CreateCustomMetricCommand(
    string MetricId,
    string Name,
    string Description,
    string MetricType, // "counter", "gauge", "histogram", "summary"
    string Category,
    Dictionary<string, string> Labels = null!,
    bool IsActive = true,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateCustomMetricResponse>;

public record CreateCustomMetricResponse(
    string MetricId,
    string Name,
    string MetricType,
    DateTime CreatedAt
);

// Record Metric Value Command
public record RecordMetricValueCommand(
    string MetricId,
    double Value,
    Dictionary<string, string>? Labels = null,
    DateTime? Timestamp = null,
    Dictionary<string, object> Context = null!
) : ICommand<RecordMetricValueResponse>;

public record RecordMetricValueResponse(
    string MetricId,
    double Value,
    DateTime RecordedAt
);

// Create Dashboard Command
public record CreateDashboardCommand(
    string DashboardId,
    string Name,
    string Description,
    List<DashboardWidgetDto> Widgets,
    string? OwnerId = null,
    bool IsPublic = false,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateDashboardResponse>;

public record CreateDashboardResponse(
    string DashboardId,
    string Name,
    DateTime CreatedAt,
    int WidgetCount
);

// Update Dashboard Command
public record UpdateDashboardCommand(
    string DashboardId,
    string? Name = null,
    string? Description = null,
    List<DashboardWidgetDto>? Widgets = null,
    bool? IsPublic = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateDashboardResponse>;

public record UpdateDashboardResponse(
    string DashboardId,
    string Name,
    DateTime UpdatedAt
);

// Generate Report Command
public record GenerateReportCommand(
    string ReportId,
    string ReportType, // "payment_summary", "merchant_performance", "transaction_analysis", etc.
    ReportParametersDto Parameters,
    string Format = "json", // "json", "csv", "pdf"
    string? Recipients = null, // email addresses for delivery
    Dictionary<string, string> Metadata = null!
) : ICommand<GenerateReportResponse>;

public record GenerateReportResponse(
    string ReportId,
    string ReportType,
    string Status,
    DateTime GeneratedAt,
    string? DownloadUrl,
    DateTime? ExpiresAt
);

// ============================================================================
// ANALYTICS QUERY CONTRACTS
// ============================================================================

// Get Payment Analytics Query
public record GetPaymentAnalyticsQuery(
    string? MerchantId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? Currency = null,
    string GroupBy = "Day", // "Hour", "Day", "Week", "Month"
    List<string>? Metrics = null // "volume", "count", "success_rate", "avg_amount"
) : IQuery<GetPaymentAnalyticsResponse>;

public record GetPaymentAnalyticsResponse(
    List<PaymentAnalyticsDataPoint> DataPoints,
    PaymentAnalyticsSummary Summary,
    DateTime FromDate,
    DateTime ToDate,
    string GroupBy
);

public record PaymentAnalyticsDataPoint(
    DateTime Date,
    decimal TotalVolume,
    int TotalCount,
    int SuccessfulCount,
    int FailedCount,
    decimal SuccessRate,
    decimal AverageAmount,
    Dictionary<string, decimal> CurrencyBreakdown,
    Dictionary<string, int> PaymentMethodBreakdown
);

public record PaymentAnalyticsSummary(
    decimal TotalVolume,
    int TotalTransactions,
    decimal SuccessRate,
    decimal AverageTransactionSize,
    decimal GrowthRate,
    Dictionary<string, decimal> TopMerchantsByVolume,
    Dictionary<string, int> PaymentMethodDistribution
);

// Get Merchant Analytics Query
public record GetMerchantAnalyticsQuery(
    string? MerchantId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string GroupBy = "Day"
) : IQuery<GetMerchantAnalyticsResponse>;

public record GetMerchantAnalyticsResponse(
    List<MerchantAnalyticsDataPoint> DataPoints,
    MerchantAnalyticsSummary Summary,
    DateTime FromDate,
    DateTime ToDate,
    string GroupBy
);

public record MerchantAnalyticsDataPoint(
    DateTime Date,
    int NewMerchants,
    int ActiveMerchants,
    int TotalMerchants,
    decimal TotalVolume,
    int TotalTransactions,
    decimal AverageTransactionSize
);

public record MerchantAnalyticsSummary(
    int TotalMerchants,
    int ActiveMerchants,
    int NewMerchantsThisPeriod,
    decimal MerchantGrowthRate,
    decimal AverageVolumePerMerchant,
    Dictionary<string, int> MerchantsByCategory,
    Dictionary<string, int> MerchantsByStatus
);

// Get Transaction Analytics Query
public record GetTransactionAnalyticsQuery(
    string? MerchantId = null,
    string? PaymentMethod = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string GroupBy = "Day"
) : IQuery<GetTransactionAnalyticsResponse>;

public record GetTransactionAnalyticsResponse(
    List<TransactionAnalyticsDataPoint> DataPoints,
    TransactionAnalyticsSummary Summary,
    DateTime FromDate,
    DateTime ToDate,
    string GroupBy
);

public record TransactionAnalyticsDataPoint(
    DateTime Date,
    int TotalTransactions,
    int SuccessfulTransactions,
    int FailedTransactions,
    int RefundedTransactions,
    decimal TotalVolume,
    decimal RefundedVolume,
    decimal SuccessRate,
    decimal RefundRate
);

public record TransactionAnalyticsSummary(
    int TotalTransactions,
    decimal TotalVolume,
    decimal SuccessRate,
    decimal RefundRate,
    decimal AverageTransactionSize,
    Dictionary<string, int> FailureReasonBreakdown,
    Dictionary<string, decimal> HourlyDistribution
);

// Get Real-time Metrics Query
public record GetRealTimeMetricsQuery(
    List<string> MetricNames,
    DateTime? FromTime = null // defaults to last hour
) : IQuery<GetRealTimeMetricsResponse>;

public record GetRealTimeMetricsResponse(
    List<RealTimeMetricDto> Metrics,
    DateTime AsOfTime,
    DateTime RefreshTime
);

public record RealTimeMetricDto(
    string MetricName,
    double CurrentValue,
    double PreviousValue,
    double ChangePercent,
    string Trend, // "up", "down", "stable"
    DateTime LastUpdated
);

// Get Dashboard Query
public record GetDashboardQuery(
    string DashboardId
) : IQuery<GetDashboardResponse>;

public record GetDashboardResponse(
    string DashboardId,
    string Name,
    string Description,
    List<DashboardWidgetReadDto> Widgets,
    string? OwnerId,
    bool IsPublic,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    Dictionary<string, string> Metadata
);

// Search Dashboards Query
public record SearchDashboardsQuery(
    string? OwnerId = null,
    bool? IsPublic = null,
    string? SearchTerm = null
) : IQuery<SearchDashboardsResponse>;

public record SearchDashboardsResponse(
    List<DashboardSummaryDto> Dashboards,
    int TotalCount
);

public record DashboardSummaryDto(
    string DashboardId,
    string Name,
    string Description,
    string? OwnerId,
    bool IsPublic,
    int WidgetCount,
    DateTime CreatedAt,
    DateTime? LastAccessed
);

// Get Custom Metrics Query
public record GetCustomMetricsQuery(
    string? Category = null,
    bool? IsActive = null
) : IQuery<GetCustomMetricsResponse>;

public record GetCustomMetricsResponse(
    List<CustomMetricDto> Metrics,
    int TotalCount
);

public record CustomMetricDto(
    string MetricId,
    string Name,
    string Description,
    string MetricType,
    string Category,
    Dictionary<string, string> Labels,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastRecorded
);

// Get Metric Values Query
public record GetMetricValuesQuery(
    string MetricId,
    DateTime? FromTime = null,
    DateTime? ToTime = null,
    string? Aggregation = "avg", // "sum", "avg", "min", "max", "count"
    string? GroupBy = null // "minute", "hour", "day"
) : IQuery<GetMetricValuesResponse>;

public record GetMetricValuesResponse(
    string MetricId,
    string MetricName,
    List<MetricValueDto> Values,
    DateTime FromTime,
    DateTime ToTime,
    string Aggregation
);

public record MetricValueDto(
    DateTime Timestamp,
    double Value,
    Dictionary<string, string>? Labels
);

// Get Report Status Query
public record GetReportStatusQuery(
    string ReportId
) : IQuery<GetReportStatusResponse>;

public record GetReportStatusResponse(
    string ReportId,
    string ReportType,
    string Status, // "pending", "generating", "completed", "failed", "expired"
    DateTime RequestedAt,
    DateTime? CompletedAt,
    string? DownloadUrl,
    DateTime? ExpiresAt,
    string? ErrorMessage,
    int ProgressPercent
);

// Get Business Intelligence Query
public record GetBusinessIntelligenceQuery(
    string AnalysisType, // "revenue_trends", "customer_behavior", "market_analysis"
    ReportParametersDto Parameters,
    string? MerchantId = null
) : IQuery<GetBusinessIntelligenceResponse>;

public record GetBusinessIntelligenceResponse(
    string AnalysisType,
    BusinessIntelligenceInsights Insights,
    List<BusinessIntelligenceChart> Charts,
    List<string> Recommendations,
    DateTime GeneratedAt
);

public record BusinessIntelligenceInsights(
    Dictionary<string, object> KeyMetrics,
    List<InsightDto> PrimaryInsights,
    List<TrendDto> Trends,
    List<AnomalyDto> Anomalies
);

public record InsightDto(
    string Title,
    string Description,
    string Impact, // "positive", "negative", "neutral"
    double Confidence,
    Dictionary<string, object> SupportingData
);

public record TrendDto(
    string MetricName,
    string Direction, // "up", "down", "stable"
    double ChangePercent,
    string Period,
    string Significance // "high", "medium", "low"
);

public record AnomalyDto(
    string MetricName,
    DateTime DetectedAt,
    double ExpectedValue,
    double ActualValue,
    double Deviation,
    string Severity // "high", "medium", "low"
);

public record BusinessIntelligenceChart(
    string ChartId,
    string Title,
    string ChartType, // "line", "bar", "pie", "area"
    List<ChartDataPoint> DataPoints,
    ChartConfiguration Configuration
);

public record ChartDataPoint(
    string Label,
    double Value,
    DateTime? Timestamp,
    Dictionary<string, object>? Metadata
);

public record ChartConfiguration(
    string XAxisLabel,
    string YAxisLabel,
    List<string> Colors,
    Dictionary<string, object> Options
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record DashboardWidgetDto(
    string WidgetId,
    string Title,
    string WidgetType, // "metric", "chart", "table", "gauge"
    WidgetConfigurationDto Configuration,
    WidgetPositionDto Position,
    Dictionary<string, string> Metadata = null!
);

public record DashboardWidgetReadDto(
    string WidgetId,
    string Title,
    string WidgetType,
    WidgetConfigurationDto Configuration,
    WidgetPositionDto Position,
    Dictionary<string, string> Metadata
);

public record WidgetConfigurationDto(
    string? MetricId = null,
    string? Query = null,
    string? ChartType = null,
    Dictionary<string, object> Options = null!,
    RefreshIntervalDto? RefreshInterval = null
);

public record WidgetPositionDto(
    int X,
    int Y,
    int Width,
    int Height
);

public record RefreshIntervalDto(
    int Seconds,
    bool AutoRefresh = true
);

public record ReportParametersDto(
    DateTime FromDate,
    DateTime ToDate,
    string? MerchantId = null,
    string? Currency = null,
    List<string>? IncludeMetrics = null,
    Dictionary<string, object> Filters = null!,
    string? GroupBy = null
);

public record EventFilterDto(
    string? EventType = null,
    string? UserId = null,
    string? MerchantId = null,
    DateTime? FromTime = null,
    DateTime? ToTime = null,
    Dictionary<string, object> PropertyFilters = null!
);

public record MetricAggregationDto(
    string MetricId,
    string AggregationType, // "sum", "avg", "min", "max", "count", "percentile"
    double? PercentileValue = null, // for percentile aggregation
    string? GroupBy = null
);

public enum AnalyticsEventType
{
    PageView,
    UserAction,
    Transaction,
    Error,
    Performance,
    Business,
    Security,
    System
}

public enum MetricType
{
    Counter,
    Gauge,
    Histogram,
    Summary
}

public enum ReportStatus
{
    Pending,
    Generating,
    Completed,
    Failed,
    Expired
}
