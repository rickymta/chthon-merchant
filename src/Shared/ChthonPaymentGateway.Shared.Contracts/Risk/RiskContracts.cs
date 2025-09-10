using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Risk;

// ============================================================================
// RISK COMMAND CONTRACTS
// ============================================================================

// Evaluate Transaction Risk Command
public record EvaluateTransactionRiskCommand(
    string TransactionId,
    string MerchantId,
    decimal Amount,
    string Currency,
    TransactionDetailsDto TransactionDetails,
    CustomerDetailsDto CustomerDetails,
    DeviceDetailsDto? DeviceDetails = null,
    Dictionary<string, object> AdditionalData = null!,
    Dictionary<string, string> Metadata = null!
) : ICommand<EvaluateTransactionRiskResponse>;

public record EvaluateTransactionRiskResponse(
    string TransactionId,
    string RiskAssessmentId,
    RiskLevel RiskLevel,
    int RiskScore, // 0-1000
    string Decision, // "approve", "decline", "review", "challenge"
    List<RiskFactorDto> RiskFactors,
    List<string> TriggeredRules,
    string? RecommendedAction,
    DateTime EvaluatedAt
);

// Create Risk Rule Command
public record CreateRiskRuleCommand(
    string RuleId,
    string RuleName,
    string Description,
    RiskRuleCriteriaDto Criteria,
    RiskRuleActionDto Action,
    int Priority = 100,
    bool IsActive = true,
    DateTime? EffectiveFrom = null,
    DateTime? EffectiveTo = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateRiskRuleResponse>;

public record CreateRiskRuleResponse(
    string RuleId,
    string RuleName,
    string Decision,
    bool IsActive,
    DateTime CreatedAt
);

// Update Risk Rule Command
public record UpdateRiskRuleCommand(
    string RuleId,
    string? RuleName = null,
    string? Description = null,
    RiskRuleCriteriaDto? Criteria = null,
    RiskRuleActionDto? Action = null,
    int? Priority = null,
    bool? IsActive = null,
    DateTime? EffectiveFrom = null,
    DateTime? EffectiveTo = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateRiskRuleResponse>;

public record UpdateRiskRuleResponse(
    string RuleId,
    string RuleName,
    bool IsActive,
    DateTime UpdatedAt
);

// Add Entity to Whitelist Command
public record AddEntityToWhitelistCommand(
    string EntityType, // "email", "ip_address", "card_bin", "device_fingerprint"
    string EntityValue,
    string Reason,
    DateTime? ExpiresAt = null,
    string? AddedBy = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<AddEntityToWhitelistResponse>;

public record AddEntityToWhitelistResponse(
    string WhitelistEntryId,
    string EntityType,
    string EntityValue,
    DateTime AddedAt,
    DateTime? ExpiresAt
);

// Add Entity to Blacklist Command
public record AddEntityToBlacklistCommand(
    string EntityType, // "email", "ip_address", "card_bin", "device_fingerprint"
    string EntityValue,
    string Reason,
    DateTime? ExpiresAt = null,
    string? AddedBy = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<AddEntityToBlacklistResponse>;

public record AddEntityToBlacklistResponse(
    string BlacklistEntryId,
    string EntityType,
    string EntityValue,
    DateTime AddedAt,
    DateTime? ExpiresAt
);

// Remove Entity from List Command
public record RemoveEntityFromListCommand(
    string ListType, // "whitelist", "blacklist"
    string EntryId,
    string Reason,
    string? RemovedBy = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<RemoveEntityFromListResponse>;

public record RemoveEntityFromListResponse(
    string EntryId,
    string ListType,
    DateTime RemovedAt,
    string Reason
);

// Train ML Model Command
public record TrainMLModelCommand(
    string ModelId,
    string ModelType, // "fraud_detection", "chargeback_prediction", "velocity_detection"
    TrainingDataConfigDto TrainingConfig,
    ModelParametersDto? Parameters = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<TrainMLModelResponse>;

public record TrainMLModelResponse(
    string ModelId,
    string TrainingJobId,
    string Status,
    DateTime TrainingStarted,
    DateTime? EstimatedCompletion
);

// Deploy ML Model Command
public record DeployMLModelCommand(
    string ModelId,
    string Version,
    string Environment, // "staging", "production"
    Dictionary<string, object> DeploymentConfig = null!,
    Dictionary<string, string> Metadata = null!
) : ICommand<DeployMLModelResponse>;

public record DeployMLModelResponse(
    string ModelId,
    string Version,
    string Environment,
    DateTime DeployedAt,
    string Status
);

// Create Risk Alert Command
public record CreateRiskAlertCommand(
    string AlertId,
    string AlertType, // "high_risk_transaction", "velocity_exceeded", "fraud_detected"
    string Severity, // "low", "medium", "high", "critical"
    string EntityType,
    string EntityId,
    string Description,
    Dictionary<string, object> AlertData,
    bool RequiresAction = true,
    string? AssignedTo = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateRiskAlertResponse>;

public record CreateRiskAlertResponse(
    string AlertId,
    string AlertType,
    string Severity,
    DateTime CreatedAt,
    string Status
);

// ============================================================================
// RISK QUERY CONTRACTS
// ============================================================================

// Get Risk Assessment Query
public record GetRiskAssessmentQuery(
    string RiskAssessmentId
) : IQuery<GetRiskAssessmentResponse>;

public record GetRiskAssessmentResponse(
    string RiskAssessmentId,
    string TransactionId,
    string MerchantId,
    RiskLevel RiskLevel,
    int RiskScore,
    string Decision,
    List<RiskFactorReadDto> RiskFactors,
    List<RiskRuleResultDto> RuleResults,
    string? RecommendedAction,
    DateTime EvaluatedAt,
    string ModelVersion,
    Dictionary<string, object> RawScores,
    Dictionary<string, string> Metadata
);

// Search Risk Assessments Query
public record SearchRiskAssessmentsQuery(
    string? MerchantId = null,
    RiskLevel? RiskLevel = null,
    string? Decision = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int? MinRiskScore = null,
    int? MaxRiskScore = null,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<SearchRiskAssessmentsResponse>;

public record SearchRiskAssessmentsResponse(
    List<RiskAssessmentSummaryDto> Assessments,
    int TotalCount,
    int PageNumber,
    int PageSize,
    RiskAssessmentMetrics Metrics
);

public record RiskAssessmentSummaryDto(
    string RiskAssessmentId,
    string TransactionId,
    string MerchantId,
    RiskLevel RiskLevel,
    int RiskScore,
    string Decision,
    DateTime EvaluatedAt,
    int TriggeredRuleCount
);

public record RiskAssessmentMetrics(
    int TotalAssessments,
    Dictionary<string, int> RiskLevelBreakdown,
    Dictionary<string, int> DecisionBreakdown,
    decimal AverageRiskScore,
    int HighRiskCount,
    decimal DeclineRate
);

// Get Risk Rules Query
public record GetRiskRulesQuery(
    bool? IsActive = null,
    string? RuleType = null
) : IQuery<GetRiskRulesResponse>;

public record GetRiskRulesResponse(
    List<RiskRuleDto> Rules,
    int TotalCount,
    int ActiveCount,
    int InactiveCount
);

public record RiskRuleDto(
    string RuleId,
    string RuleName,
    string Description,
    RiskRuleCriteriaReadDto Criteria,
    RiskRuleActionReadDto Action,
    int Priority,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? EffectiveFrom,
    DateTime? EffectiveTo,
    RiskRuleStatistics Statistics,
    Dictionary<string, string> Metadata
);

public record RiskRuleStatistics(
    int TotalEvaluations,
    int TotalTriggers,
    decimal TriggerRate,
    DateTime? LastTriggered,
    int RecentTriggers // last 24 hours
);

// Get Entity Risk Profile Query
public record GetEntityRiskProfileQuery(
    string EntityType, // "merchant", "customer", "card_bin", "ip_address"
    string EntityId
) : IQuery<GetEntityRiskProfileResponse>;

public record GetEntityRiskProfileResponse(
    string EntityType,
    string EntityId,
    RiskProfileDto RiskProfile,
    List<RiskEventDto> RecentEvents,
    EntityRiskStatistics Statistics,
    DateTime LastUpdated
);

public record RiskProfileDto(
    RiskLevel CurrentRiskLevel,
    int RiskScore,
    decimal FraudRate,
    decimal ChargebackRate,
    int TransactionCount,
    decimal TotalVolume,
    DateTime FirstSeen,
    DateTime LastSeen,
    Dictionary<string, object> RiskIndicators
);

public record RiskEventDto(
    string EventId,
    string EventType, // "high_risk_transaction", "chargeback", "fraud_alert"
    DateTime EventDate,
    string Description,
    RiskLevel Severity,
    Dictionary<string, object> EventData
);

public record EntityRiskStatistics(
    int Last30DayTransactions,
    decimal Last30DayVolume,
    int Last30DayChargebacks,
    int Last30DayDisputes,
    decimal RecentFraudRate,
    decimal RecentDeclineRate
);

// Check Whitelist/Blacklist Query
public record CheckEntityListsQuery(
    string EntityType,
    string EntityValue
) : IQuery<CheckEntityListsResponse>;

public record CheckEntityListsResponse(
    string EntityType,
    string EntityValue,
    bool IsWhitelisted,
    bool IsBlacklisted,
    WhitelistEntryDto? WhitelistEntry,
    BlacklistEntryDto? BlacklistEntry,
    DateTime CheckedAt
);

public record WhitelistEntryDto(
    string EntryId,
    string Reason,
    DateTime AddedAt,
    DateTime? ExpiresAt,
    string? AddedBy
);

public record BlacklistEntryDto(
    string EntryId,
    string Reason,
    DateTime AddedAt,
    DateTime? ExpiresAt,
    string? AddedBy
);

// Get Risk Analytics Query
public record GetRiskAnalyticsQuery(
    string? MerchantId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string GroupBy = "Day"
) : IQuery<GetRiskAnalyticsResponse>;

public record GetRiskAnalyticsResponse(
    List<RiskAnalyticsDataPoint> DataPoints,
    RiskAnalyticsSummary Summary,
    DateTime FromDate,
    DateTime ToDate,
    string GroupBy
);

public record RiskAnalyticsDataPoint(
    DateTime Date,
    int TotalTransactions,
    int HighRiskTransactions,
    int DeclinedTransactions,
    decimal DeclineRate,
    decimal FraudRate,
    decimal AverageRiskScore,
    Dictionary<string, int> RiskLevelBreakdown
);

public record RiskAnalyticsSummary(
    int TotalTransactions,
    int TotalHighRisk,
    decimal OverallDeclineRate,
    decimal OverallFraudRate,
    decimal AverageRiskScore,
    Dictionary<string, int> TopRiskFactors,
    Dictionary<string, int> TopTriggeredRules
);

// Get ML Model Performance Query
public record GetMLModelPerformanceQuery(
    string ModelId,
    string? Version = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null
) : IQuery<GetMLModelPerformanceResponse>;

public record GetMLModelPerformanceResponse(
    string ModelId,
    string Version,
    MLModelMetrics Performance,
    List<MLModelPredictionDto> RecentPredictions,
    DateTime LastEvaluated
);

public record MLModelMetrics(
    decimal Accuracy,
    decimal Precision,
    decimal Recall,
    decimal F1Score,
    decimal FalsePositiveRate,
    decimal FalseNegativeRate,
    int TotalPredictions,
    Dictionary<string, decimal> FeatureImportance
);

public record MLModelPredictionDto(
    string PredictionId,
    string TransactionId,
    decimal PredictedScore,
    string PredictedClass,
    string ActualClass,
    bool IsCorrect,
    DateTime PredictedAt
);

// Get Risk Alerts Query
public record GetRiskAlertsQuery(
    string? AlertType = null,
    string? Severity = null,
    string? Status = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? AssignedTo = null,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<GetRiskAlertsResponse>;

public record GetRiskAlertsResponse(
    List<RiskAlertDto> Alerts,
    int TotalCount,
    int PageNumber,
    int PageSize,
    RiskAlertMetrics Metrics
);

public record RiskAlertDto(
    string AlertId,
    string AlertType,
    string Severity,
    string EntityType,
    string EntityId,
    string Description,
    string Status, // "open", "investigating", "resolved", "dismissed"
    bool RequiresAction,
    string? AssignedTo,
    DateTime CreatedAt,
    DateTime? ResolvedAt,
    Dictionary<string, object> AlertData,
    Dictionary<string, string> Metadata
);

public record RiskAlertMetrics(
    int TotalAlerts,
    int OpenAlerts,
    int ResolvedAlerts,
    Dictionary<string, int> SeverityBreakdown,
    Dictionary<string, int> TypeBreakdown,
    decimal ResolutionRate
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record TransactionDetailsDto(
    string PaymentMethod,
    string? CardBin = null,
    string? LastFourDigits = null,
    string? PaymentProcessor = null,
    DateTime TransactionTime = default,
    string? MerchantCategory = null,
    Dictionary<string, object> AdditionalFields = null!
);

public record CustomerDetailsDto(
    string? CustomerId = null,
    string? Email = null,
    string? PhoneNumber = null,
    AddressDto? BillingAddress = null,
    AddressDto? ShippingAddress = null,
    DateTime? CustomerSince = null,
    int? PreviousTransactionCount = null,
    Dictionary<string, object> AdditionalFields = null!
);

public record DeviceDetailsDto(
    string? DeviceFingerprint = null,
    string? IpAddress = null,
    string? UserAgent = null,
    string? SessionId = null,
    GeoLocationDto? GeoLocation = null,
    Dictionary<string, object> AdditionalFields = null!
);

public record GeoLocationDto(
    decimal Latitude,
    decimal Longitude,
    string? Country = null,
    string? City = null,
    string? Region = null
);

public record AddressDto(
    string? Line1 = null,
    string? Line2 = null,
    string? City = null,
    string? State = null,
    string? PostalCode = null,
    string? Country = null
);

public record RiskFactorDto(
    string FactorType,
    string Description,
    decimal Weight,
    int Score,
    string Impact // "positive", "negative", "neutral"
);

public record RiskFactorReadDto(
    string FactorType,
    string Description,
    decimal Weight,
    int Score,
    string Impact,
    Dictionary<string, object> Details
);

public record RiskRuleCriteriaDto(
    List<RiskConditionDto> Conditions,
    string Logic = "AND" // "AND", "OR"
);

public record RiskRuleCriteriaReadDto(
    List<RiskConditionDto> Conditions,
    string Logic
);

public record RiskConditionDto(
    string Field,
    string Operator, // "equals", "not_equals", "greater_than", "less_than", "contains", "in_list"
    object Value,
    string? ValueType = null // "string", "number", "boolean", "datetime"
);

public record RiskRuleActionDto(
    string ActionType, // "decline", "approve", "review", "challenge", "score"
    Dictionary<string, object> Parameters = null!
);

public record RiskRuleActionReadDto(
    string ActionType,
    Dictionary<string, object> Parameters
);

public record RiskRuleResultDto(
    string RuleId,
    string RuleName,
    bool Triggered,
    string? ActionTaken,
    int ScoreContribution,
    Dictionary<string, object> EvaluationDetails
);

public record TrainingDataConfigDto(
    DateTime FromDate,
    DateTime ToDate,
    List<string>? IncludeFeatures = null,
    List<string>? ExcludeFeatures = null,
    Dictionary<string, object> FilterCriteria = null!,
    int? MaxSamples = null
);

public record ModelParametersDto(
    string Algorithm = "random_forest",
    Dictionary<string, object> Hyperparameters = null!,
    decimal TrainingDataRatio = 0.8m,
    int? RandomSeed = null
);

public enum RiskLevel
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

public enum RiskDecision
{
    Approve,
    Decline,
    Review,
    Challenge
}

public enum RiskAlertStatus
{
    Open,
    Investigating,
    Resolved,
    Dismissed
}
