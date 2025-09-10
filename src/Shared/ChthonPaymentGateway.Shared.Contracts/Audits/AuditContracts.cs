using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Audits;

// ============================================================================
// AUDIT COMMAND CONTRACTS
// ============================================================================

// Create Audit Log Command
public record CreateAuditLogCommand(
    string AuditId,
    string EventType, // "created", "updated", "deleted", "accessed", "approved", "rejected"
    string EntityType, // "merchant", "payment", "order", "user", "configuration"
    string EntityId,
    string Action,
    string? UserId = null,
    string? UserType = null, // "admin", "merchant", "system", "api"
    AuditDetailsDto Details = null!,
    string? IpAddress = null,
    string? UserAgent = null,
    string? Source = null, // "web", "api", "system", "mobile"
    DateTime? Timestamp = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateAuditLogResponse>;

public record CreateAuditLogResponse(
    string AuditId,
    DateTime Timestamp,
    string Status
);

// Bulk Create Audit Logs Command
public record BulkCreateAuditLogsCommand(
    List<BulkAuditLogDto> AuditLogs
) : ICommand<BulkCreateAuditLogsResponse>;

public record BulkCreateAuditLogsResponse(
    int SuccessfulCount,
    int FailedCount,
    List<string> AuditIds,
    DateTime ProcessedAt
);

// Create Compliance Report Command
public record CreateComplianceReportCommand(
    string ReportId,
    string ReportType, // "pci_dss", "gdpr", "sox", "custom"
    ComplianceReportParametersDto Parameters,
    string RequestedBy,
    string? Description = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateComplianceReportResponse>;

public record CreateComplianceReportResponse(
    string ReportId,
    string ReportType,
    string Status,
    DateTime RequestedAt,
    DateTime? EstimatedCompletion
);

// Archive Audit Logs Command
public record ArchiveAuditLogsCommand(
    DateTime ArchiveBeforeDate,
    string? EntityType = null,
    bool DeleteAfterArchive = false,
    string? ArchiveLocation = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<ArchiveAuditLogsResponse>;

public record ArchiveAuditLogsResponse(
    string ArchiveId,
    int ArchivedCount,
    DateTime ArchivedAt,
    string ArchiveLocation,
    long ArchiveSize
);

// Create Audit Alert Rule Command
public record CreateAuditAlertRuleCommand(
    string RuleId,
    string RuleName,
    string Description,
    AuditAlertCriteriaDto Criteria,
    AlertActionDto Action,
    bool IsActive = true,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateAuditAlertRuleResponse>;

public record CreateAuditAlertRuleResponse(
    string RuleId,
    string RuleName,
    bool IsActive,
    DateTime CreatedAt
);

// Update Audit Alert Rule Command
public record UpdateAuditAlertRuleCommand(
    string RuleId,
    string? RuleName = null,
    string? Description = null,
    AuditAlertCriteriaDto? Criteria = null,
    AlertActionDto? Action = null,
    bool? IsActive = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateAuditAlertRuleResponse>;

public record UpdateAuditAlertRuleResponse(
    string RuleId,
    string RuleName,
    bool IsActive,
    DateTime UpdatedAt
);

// ============================================================================
// AUDIT QUERY CONTRACTS
// ============================================================================

// Get Audit Log Query
public record GetAuditLogQuery(
    string AuditId
) : IQuery<GetAuditLogResponse>;

public record GetAuditLogResponse(
    string AuditId,
    string EventType,
    string EntityType,
    string EntityId,
    string? UserId,
    string? UserType,
    string Action,
    AuditDetailsReadDto Details,
    string? IpAddress,
    string? UserAgent,
    string? Source,
    DateTime Timestamp,
    Dictionary<string, string> Metadata
);

// Search Audit Logs Query
public record SearchAuditLogsQuery(
    string? EntityType = null,
    string? EntityId = null,
    string? EventType = null,
    string? UserId = null,
    string? UserType = null,
    string? Action = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? IpAddress = null,
    string? Source = null,
    int PageNumber = 1,
    int PageSize = 50
) : IQuery<SearchAuditLogsResponse>;

public record SearchAuditLogsResponse(
    List<AuditLogSummaryDto> AuditLogs,
    int TotalCount,
    int PageNumber,
    int PageSize,
    AuditSearchMetrics Metrics
);

public record AuditLogSummaryDto(
    string AuditId,
    string EventType,
    string EntityType,
    string EntityId,
    string? UserId,
    string? UserType,
    string Action,
    DateTime Timestamp,
    string? IpAddress,
    string? Source
);

public record AuditSearchMetrics(
    int TotalEvents,
    Dictionary<string, int> EventTypeBreakdown,
    Dictionary<string, int> EntityTypeBreakdown,
    Dictionary<string, int> UserTypeBreakdown,
    Dictionary<string, int> ActionBreakdown,
    Dictionary<string, int> SourceBreakdown
);

// Get Entity Audit Trail Query
public record GetEntityAuditTrailQuery(
    string EntityType,
    string EntityId,
    DateTime? FromDate = null,
    DateTime? ToDate = null
) : IQuery<GetEntityAuditTrailResponse>;

public record GetEntityAuditTrailResponse(
    string EntityType,
    string EntityId,
    List<EntityAuditTrailDto> AuditTrail,
    EntityAuditSummary Summary,
    DateTime GeneratedAt
);

public record EntityAuditTrailDto(
    string AuditId,
    string EventType,
    string Action,
    string? UserId,
    string? UserType,
    AuditDetailsReadDto Details,
    DateTime Timestamp,
    string? Source
);

public record EntityAuditSummary(
    int TotalEvents,
    DateTime FirstEvent,
    DateTime LastEvent,
    Dictionary<string, int> EventTypeCount,
    List<string> RecentUsers,
    List<string> RecentActions
);

// Get User Activity Query
public record GetUserActivityQuery(
    string UserId,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? EntityType = null,
    int PageNumber = 1,
    int PageSize = 50
) : IQuery<GetUserActivityResponse>;

public record GetUserActivityResponse(
    string UserId,
    List<UserActivityDto> Activities,
    int TotalCount,
    int PageNumber,
    int PageSize,
    UserActivitySummary Summary
);

public record UserActivityDto(
    string AuditId,
    string EventType,
    string EntityType,
    string EntityId,
    string Action,
    DateTime Timestamp,
    string? IpAddress,
    string? Source,
    Dictionary<string, object> Details
);

public record UserActivitySummary(
    int TotalActivities,
    DateTime FirstActivity,
    DateTime LastActivity,
    Dictionary<string, int> EntityTypeBreakdown,
    Dictionary<string, int> ActionBreakdown,
    List<string> RecentIpAddresses,
    List<string> RecentSources
);

// Get Compliance Report Query
public record GetComplianceReportQuery(
    string ReportId
) : IQuery<GetComplianceReportResponse>;

public record GetComplianceReportResponse(
    string ReportId,
    string ReportType,
    string Status,
    ComplianceReportDataDto? ReportData,
    DateTime RequestedAt,
    DateTime? CompletedAt,
    string RequestedBy,
    string? Description,
    string? DownloadUrl,
    Dictionary<string, string> Metadata
);

// Get Audit Analytics Query
public record GetAuditAnalyticsQuery(
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? EntityType = null,
    string? UserType = null,
    string GroupBy = "Day"
) : IQuery<GetAuditAnalyticsResponse>;

public record GetAuditAnalyticsResponse(
    List<AuditAnalyticsDataPoint> DataPoints,
    AuditAnalyticsSummary Summary,
    DateTime FromDate,
    DateTime ToDate,
    string GroupBy
);

public record AuditAnalyticsDataPoint(
    DateTime Date,
    int TotalEvents,
    Dictionary<string, int> EventTypeBreakdown,
    Dictionary<string, int> EntityTypeBreakdown,
    Dictionary<string, int> UserTypeBreakdown,
    int UniqueUsers,
    int UniqueEntities
);

public record AuditAnalyticsSummary(
    int TotalEvents,
    int UniqueUsers,
    int UniqueEntities,
    Dictionary<string, int> TopEventTypes,
    Dictionary<string, int> TopEntityTypes,
    Dictionary<string, int> TopUsers,
    List<string> SuspiciousActivities
);

// Get Security Events Query
public record GetSecurityEventsQuery(
    string? EventType = null, // "failed_login", "privilege_escalation", "data_access", "configuration_change"
    string? Severity = null, // "low", "medium", "high", "critical"
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<GetSecurityEventsResponse>;

public record GetSecurityEventsResponse(
    List<SecurityEventDto> SecurityEvents,
    int TotalCount,
    int PageNumber,
    int PageSize,
    SecurityEventsSummary Summary
);

public record SecurityEventDto(
    string EventId,
    string EventType,
    string Severity,
    string Description,
    string? UserId,
    string? IpAddress,
    string? UserAgent,
    DateTime Timestamp,
    Dictionary<string, object> EventData,
    bool IsResolved,
    DateTime? ResolvedAt
);

public record SecurityEventsSummary(
    int TotalEvents,
    Dictionary<string, int> SeverityBreakdown,
    Dictionary<string, int> EventTypeBreakdown,
    int UnresolvedEvents,
    List<string> TopIpAddresses,
    List<string> TopUserAgents
);

// Get Audit Alert Rules Query
public record GetAuditAlertRulesQuery(
    bool? IsActive = null
) : IQuery<GetAuditAlertRulesResponse>;

public record GetAuditAlertRulesResponse(
    List<AuditAlertRuleDto> Rules,
    int TotalCount
);

public record AuditAlertRuleDto(
    string RuleId,
    string RuleName,
    string Description,
    AuditAlertCriteriaReadDto Criteria,
    AlertActionReadDto Action,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastTriggered,
    int TriggerCount
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record AuditDetailsDto(
    Dictionary<string, object>? OldValues = null,
    Dictionary<string, object>? NewValues = null,
    Dictionary<string, object>? ChangedFields = null,
    string? Description = null,
    string? AdditionalInfo = null,
    Dictionary<string, object> CustomData = null!
);

public record AuditDetailsReadDto(
    Dictionary<string, object>? OldValues,
    Dictionary<string, object>? NewValues,
    Dictionary<string, object>? ChangedFields,
    string? Description,
    string? AdditionalInfo,
    Dictionary<string, object> CustomData
);

public record BulkAuditLogDto(
    string AuditId,
    string EventType,
    string EntityType,
    string EntityId,
    string? UserId,
    string? UserType,
    string Action,
    AuditDetailsDto Details,
    string? IpAddress,
    string? UserAgent,
    string? Source,
    DateTime? Timestamp,
    Dictionary<string, string> Metadata
);

public record ComplianceReportParametersDto(
    DateTime FromDate,
    DateTime ToDate,
    List<string>? EntityTypes = null,
    List<string>? EventTypes = null,
    List<string>? UserTypes = null,
    Dictionary<string, object> Filters = null!,
    bool IncludePersonalData = false,
    string? Format = "json" // "json", "csv", "pdf"
);

public record ComplianceReportDataDto(
    ComplianceReportSummary Summary,
    List<ComplianceViolationDto> Violations,
    List<ComplianceCheckDto> ComplianceChecks,
    Dictionary<string, object> RawData
);

public record ComplianceReportSummary(
    int TotalEvents,
    int ViolationCount,
    decimal ComplianceScore,
    Dictionary<string, bool> ComplianceChecks,
    List<string> Recommendations
);

public record ComplianceViolationDto(
    string ViolationId,
    string ViolationType,
    string Severity,
    string Description,
    string EntityType,
    string EntityId,
    DateTime OccurredAt,
    bool IsResolved,
    Dictionary<string, object> Details
);

public record ComplianceCheckDto(
    string CheckName,
    string CheckType,
    bool Passed,
    string? FailureReason,
    decimal Score,
    Dictionary<string, object> CheckDetails
);

public record AuditAlertCriteriaDto(
    List<string>? EventTypes = null,
    List<string>? EntityTypes = null,
    List<string>? Actions = null,
    int? EventCountThreshold = null,
    TimeSpan? TimeWindow = null,
    List<AuditFilterDto>? CustomFilters = null
);

public record AuditAlertCriteriaReadDto(
    List<string>? EventTypes,
    List<string>? EntityTypes,
    List<string>? Actions,
    int? EventCountThreshold,
    TimeSpan? TimeWindow,
    List<AuditFilterDto>? CustomFilters
);

public record AuditFilterDto(
    string FieldName,
    string Operator, // "equals", "contains", "starts_with", "greater_than", "less_than"
    object Value,
    bool IsNegated = false
);

public record AlertActionDto(
    string ActionType, // "email", "webhook", "log", "notification"
    Dictionary<string, object> ActionParameters,
    string? Severity = "medium"
);

public record AlertActionReadDto(
    string ActionType,
    Dictionary<string, object> ActionParameters,
    string? Severity
);

public enum AuditEventType
{
    Created,
    Updated,
    Deleted,
    Accessed,
    Approved,
    Rejected,
    LoggedIn,
    LoggedOut,
    PasswordChanged,
    PermissionGranted,
    PermissionRevoked,
    ConfigurationChanged,
    SystemEvent,
    SecurityEvent,
    ComplianceEvent
}

public enum AuditEntityType
{
    User,
    Merchant,
    Payment,
    Order,
    Transaction,
    Settlement,
    Dispute,
    Configuration,
    ApiKey,
    Role,
    Permission,
    Report
}

public enum ComplianceReportType
{
    PCI_DSS,
    GDPR,
    SOX,
    ISO27001,
    Custom
}

public enum SecurityEventSeverity
{
    Low,
    Medium,
    High,
    Critical
}
