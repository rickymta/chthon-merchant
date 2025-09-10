using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Compliance;

// ============================================================================
// COMPLIANCE COMMAND CONTRACTS
// ============================================================================

// Create Compliance Check Command
public record CreateComplianceCheckCommand(
    string CheckId,
    string CheckType, // "kyc", "aml", "pci_dss", "gdpr", "sanctions", "regulatory"
    string EntityType, // "merchant", "customer", "transaction"
    string EntityId,
    ComplianceCheckConfigDto Configuration,
    string? InitiatedBy = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateComplianceCheckResponse>;

public record CreateComplianceCheckResponse(
    string CheckId,
    string CheckType,
    string Status,
    DateTime InitiatedAt,
    DateTime? EstimatedCompletion
);

// Update Compliance Status Command
public record UpdateComplianceStatusCommand(
    string CheckId,
    string Status, // "pending", "in_progress", "passed", "failed", "requires_review", "expired"
    string? StatusReason = null,
    ComplianceResultDto? Result = null,
    string? ReviewedBy = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateComplianceStatusResponse>;

public record UpdateComplianceStatusResponse(
    string CheckId,
    string Status,
    DateTime UpdatedAt,
    string? NextAction
);

// Submit KYC Documents Command
public record SubmitKycDocumentsCommand(
    string EntityId,
    string EntityType, // "merchant", "customer"
    List<KycDocumentDto> Documents,
    string? SubmittedBy = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<SubmitKycDocumentsResponse>;

public record SubmitKycDocumentsResponse(
    string SubmissionId,
    string EntityId,
    List<string> DocumentIds,
    string Status,
    DateTime SubmittedAt
);

// Create Sanctions Check Command
public record CreateSanctionsCheckCommand(
    string CheckId,
    string EntityType,
    string EntityId,
    SanctionsCheckDataDto CheckData,
    string? InitiatedBy = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateSanctionsCheckResponse>;

public record CreateSanctionsCheckResponse(
    string CheckId,
    string Status,
    DateTime InitiatedAt,
    List<SanctionsMatchDto> Matches
);

// Create PCI DSS Assessment Command
public record CreatePciDssAssessmentCommand(
    string AssessmentId,
    string MerchantId,
    string AssessmentType, // "saq_a", "saq_b", "saq_c", "saq_d", "onsite"
    PciDssConfigDto Configuration,
    string? AssessorId = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreatePciDssAssessmentResponse>;

public record CreatePciDssAssessmentResponse(
    string AssessmentId,
    string AssessmentType,
    string Status,
    DateTime InitiatedAt,
    DateTime? DueDate
);

// Submit PCI DSS Evidence Command
public record SubmitPciDssEvidenceCommand(
    string AssessmentId,
    List<PciDssEvidenceDto> Evidence,
    string? SubmittedBy = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<SubmitPciDssEvidenceResponse>;

public record SubmitPciDssEvidenceResponse(
    string AssessmentId,
    List<string> EvidenceIds,
    DateTime SubmittedAt,
    string Status
);

// Create GDPR Data Request Command
public record CreateGdprDataRequestCommand(
    string RequestId,
    string RequestType, // "access", "rectification", "erasure", "portability", "restriction"
    string DataSubjectId,
    string? DataSubjectEmail = null,
    GdprRequestDetailsDto Details = null!,
    string? RequestedBy = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateGdprDataRequestResponse>;

public record CreateGdprDataRequestResponse(
    string RequestId,
    string RequestType,
    string Status,
    DateTime RequestedAt,
    DateTime DueDate
);

// Process GDPR Request Command
public record ProcessGdprRequestCommand(
    string RequestId,
    string Action, // "approve", "reject", "fulfill"
    string? ActionReason = null,
    GdprRequestResultDto? Result = null,
    string? ProcessedBy = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<ProcessGdprRequestResponse>;

public record ProcessGdprRequestResponse(
    string RequestId,
    string Action,
    string Status,
    DateTime ProcessedAt
);

// Create Compliance Policy Command
public record CreateCompliancePolicyCommand(
    string PolicyId,
    string PolicyName,
    string PolicyType, // "kyc", "aml", "data_retention", "privacy", "security"
    string Description,
    CompliancePolicyConfigDto Configuration,
    DateTime EffectiveFrom,
    DateTime? EffectiveTo = null,
    bool IsActive = true,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateCompliancePolicyResponse>;

public record CreateCompliancePolicyResponse(
    string PolicyId,
    string PolicyName,
    string PolicyType,
    DateTime EffectiveFrom,
    DateTime CreatedAt
);

// Update Compliance Policy Command
public record UpdateCompliancePolicyCommand(
    string PolicyId,
    string? PolicyName = null,
    string? Description = null,
    CompliancePolicyConfigDto? Configuration = null,
    DateTime? EffectiveFrom = null,
    DateTime? EffectiveTo = null,
    bool? IsActive = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateCompliancePolicyResponse>;

public record UpdateCompliancePolicyResponse(
    string PolicyId,
    string PolicyName,
    DateTime UpdatedAt
);

// ============================================================================
// COMPLIANCE QUERY CONTRACTS
// ============================================================================

// Get Compliance Check Query
public record GetComplianceCheckQuery(
    string CheckId
) : IQuery<GetComplianceCheckResponse>;

public record GetComplianceCheckResponse(
    string CheckId,
    string CheckType,
    string EntityType,
    string EntityId,
    string Status,
    ComplianceCheckConfigReadDto Configuration,
    ComplianceResultReadDto? Result,
    DateTime InitiatedAt,
    DateTime? CompletedAt,
    string? InitiatedBy,
    string? ReviewedBy,
    List<ComplianceCheckHistoryDto> History,
    Dictionary<string, string> Metadata
);

// Search Compliance Checks Query
public record SearchComplianceChecksQuery(
    string? CheckType = null,
    string? EntityType = null,
    string? EntityId = null,
    string? Status = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? InitiatedBy = null,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<SearchComplianceChecksResponse>;

public record SearchComplianceChecksResponse(
    List<ComplianceCheckSummaryDto> Checks,
    int TotalCount,
    int PageNumber,
    int PageSize,
    ComplianceCheckMetrics Metrics
);

public record ComplianceCheckSummaryDto(
    string CheckId,
    string CheckType,
    string EntityType,
    string EntityId,
    string Status,
    DateTime InitiatedAt,
    DateTime? CompletedAt,
    string? InitiatedBy,
    bool RequiresReview,
    string? RiskLevel
);

public record ComplianceCheckMetrics(
    int TotalChecks,
    Dictionary<string, int> StatusBreakdown,
    Dictionary<string, int> TypeBreakdown,
    int PendingReview,
    int Failed,
    decimal PassRate
);

// Get Entity Compliance Status Query
public record GetEntityComplianceStatusQuery(
    string EntityType,
    string EntityId
) : IQuery<GetEntityComplianceStatusResponse>;

public record GetEntityComplianceStatusResponse(
    string EntityType,
    string EntityId,
    ComplianceStatusDto OverallStatus,
    List<ComplianceRequirementDto> Requirements,
    List<ComplianceCheckSummaryDto> RecentChecks,
    ComplianceRiskAssessment RiskAssessment,
    DateTime LastUpdated
);

public record ComplianceStatusDto(
    string Status, // "compliant", "non_compliant", "pending", "under_review"
    decimal ComplianceScore, // 0-100
    DateTime LastAssessment,
    DateTime? NextAssessment,
    List<string> OutstandingRequirements,
    List<string> Violations
);

public record ComplianceRequirementDto(
    string RequirementId,
    string RequirementType,
    string Description,
    string Status, // "met", "not_met", "pending", "na"
    DateTime? LastChecked,
    DateTime? DueDate,
    string? Evidence,
    bool IsMandatory
);

public record ComplianceRiskAssessment(
    string RiskLevel, // "low", "medium", "high", "critical"
    int RiskScore,
    List<ComplianceRiskFactorDto> RiskFactors,
    DateTime AssessedAt,
    string? AssessedBy
);

public record ComplianceRiskFactorDto(
    string FactorType,
    string Description,
    string Impact, // "low", "medium", "high"
    int Score,
    Dictionary<string, object> Details
);

// Get KYC Status Query
public record GetKycStatusQuery(
    string EntityId,
    string EntityType
) : IQuery<GetKycStatusResponse>;

public record GetKycStatusResponse(
    string EntityId,
    string EntityType,
    KycStatusDto KycStatus,
    List<KycDocumentStatusDto> Documents,
    List<KycCheckDto> Checks,
    DateTime LastUpdated
);

public record KycStatusDto(
    string Status, // "not_started", "in_progress", "approved", "rejected", "expired"
    string Tier, // "basic", "enhanced", "full"
    DateTime? ApprovedAt,
    DateTime? ExpiresAt,
    string? RejectionReason,
    List<string> MissingDocuments,
    decimal CompletionPercentage
);

public record KycDocumentStatusDto(
    string DocumentId,
    string DocumentType, // "passport", "drivers_license", "utility_bill", "bank_statement"
    string Status, // "pending", "approved", "rejected", "expired"
    DateTime SubmittedAt,
    DateTime? ReviewedAt,
    string? RejectionReason,
    DateTime? ExpiresAt
);

public record KycCheckDto(
    string CheckId,
    string CheckType, // "identity_verification", "address_verification", "document_verification"
    string Status,
    DateTime PerformedAt,
    KycCheckResult? Result
);

public record KycCheckResult(
    bool Passed,
    decimal ConfidenceScore,
    List<string> Flags,
    Dictionary<string, object> Details
);

// Get Sanctions Check Results Query
public record GetSanctionsCheckResultsQuery(
    string CheckId
) : IQuery<GetSanctionsCheckResultsResponse>;

public record GetSanctionsCheckResultsResponse(
    string CheckId,
    string Status,
    List<SanctionsMatchDto> Matches,
    SanctionsCheckSummary Summary,
    DateTime CheckedAt,
    Dictionary<string, object> CheckData
);

public record SanctionsMatchDto(
    string MatchId,
    string ListType, // "ofac", "eu", "un", "pep", "adverse_media"
    string MatchName,
    decimal MatchScore, // 0-100
    string MatchReason,
    Dictionary<string, object> EntityDetails,
    bool IsFalsePositive
);

public record SanctionsCheckSummary(
    int TotalMatches,
    int HighRiskMatches,
    int MediumRiskMatches,
    int LowRiskMatches,
    bool RequiresReview,
    string RecommendedAction
);

// Get PCI DSS Compliance Status Query
public record GetPciDssComplianceStatusQuery(
    string MerchantId
) : IQuery<GetPciDssComplianceStatusResponse>;

public record GetPciDssComplianceStatusResponse(
    string MerchantId,
    PciDssComplianceStatus Status,
    List<PciDssRequirementDto> Requirements,
    List<PciDssAssessmentSummaryDto> Assessments,
    DateTime LastUpdated
);

public record PciDssComplianceStatus(
    string Status, // "compliant", "non_compliant", "in_progress", "expired"
    string Level, // "level_1", "level_2", "level_3", "level_4"
    DateTime? CertificationDate,
    DateTime? ExpirationDate,
    string? AssessmentType,
    decimal ComplianceScore,
    List<string> OutstandingItems
);

public record PciDssRequirementDto(
    string RequirementId,
    string Category,
    string Description,
    string Status, // "met", "not_met", "not_applicable", "compensating_control"
    string? Evidence,
    DateTime? LastTested,
    bool IsCritical
);

public record PciDssAssessmentSummaryDto(
    string AssessmentId,
    string AssessmentType,
    string Status,
    DateTime InitiatedAt,
    DateTime? CompletedAt,
    string? AssessorId,
    decimal Score
);

// Get GDPR Compliance Status Query
public record GetGdprComplianceStatusQuery(
    string? EntityId = null,
    string? DataType = null
) : IQuery<GetGdprComplianceStatusResponse>;

public record GetGdprComplianceStatusResponse(
    GdprComplianceOverview Overview,
    List<GdprDataRequestSummaryDto> RecentRequests,
    List<GdprComplianceItemDto> ComplianceItems,
    DateTime LastUpdated
);

public record GdprComplianceOverview(
    string OverallStatus,
    int PendingRequests,
    int OverdueRequests,
    decimal ComplianceScore,
    Dictionary<string, int> RequestTypeBreakdown,
    List<string> RiskAreas
);

public record GdprDataRequestSummaryDto(
    string RequestId,
    string RequestType,
    string DataSubjectId,
    string Status,
    DateTime RequestedAt,
    DateTime DueDate,
    bool IsOverdue,
    string? ProcessedBy
);

public record GdprComplianceItemDto(
    string ItemType, // "consent_management", "data_mapping", "privacy_policy", "breach_procedures"
    string Description,
    string Status, // "compliant", "non_compliant", "under_review", "not_applicable"
    DateTime? LastReviewed,
    DateTime? NextReview,
    List<string> RequiredActions
);

// Get Compliance Analytics Query
public record GetComplianceAnalyticsQuery(
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? ComplianceType = null,
    string GroupBy = "Month"
) : IQuery<GetComplianceAnalyticsResponse>;

public record GetComplianceAnalyticsResponse(
    List<ComplianceAnalyticsDataPoint> DataPoints,
    ComplianceAnalyticsSummary Summary,
    DateTime FromDate,
    DateTime ToDate,
    string GroupBy
);

public record ComplianceAnalyticsDataPoint(
    DateTime Date,
    int TotalChecks,
    int PassedChecks,
    int FailedChecks,
    int PendingChecks,
    decimal PassRate,
    Dictionary<string, int> CheckTypeBreakdown
);

public record ComplianceAnalyticsSummary(
    int TotalChecks,
    decimal OverallPassRate,
    Dictionary<string, decimal> PassRateByType,
    Dictionary<string, int> TopFailureReasons,
    List<ComplianceTrendDto> Trends
);

public record ComplianceTrendDto(
    string MetricName,
    string TrendDirection, // "improving", "declining", "stable"
    decimal ChangePercent,
    string Period
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record ComplianceCheckConfigDto(
    List<string> CheckTypes,
    Dictionary<string, object> Parameters = null!,
    string? ThirdPartyProvider = null,
    bool AutoProcess = false,
    Dictionary<string, string> Settings = null!
);

public record ComplianceCheckConfigReadDto(
    List<string> CheckTypes,
    Dictionary<string, object> Parameters,
    string? ThirdPartyProvider,
    bool AutoProcess,
    Dictionary<string, string> Settings
);

public record ComplianceResultDto(
    bool Passed,
    string? FailureReason = null,
    decimal? Score = null,
    Dictionary<string, object> Details = null!,
    List<string>? Recommendations = null
);

public record ComplianceResultReadDto(
    bool Passed,
    string? FailureReason,
    decimal? Score,
    Dictionary<string, object> Details,
    List<string>? Recommendations
);

public record KycDocumentDto(
    string DocumentType, // "passport", "drivers_license", "utility_bill", "bank_statement"
    string? DocumentNumber = null,
    DateTime? ExpirationDate = null,
    byte[]? FileData = null,
    string? FileName = null,
    string? MimeType = null,
    Dictionary<string, string> Metadata = null!
);

public record SanctionsCheckDataDto(
    string? FullName = null,
    string? FirstName = null,
    string? LastName = null,
    DateTime? DateOfBirth = null,
    string? Nationality = null,
    string? PassportNumber = null,
    AddressDto? Address = null,
    string? CompanyName = null,
    Dictionary<string, string> AdditionalData = null!
);

public record AddressDto(
    string? Street = null,
    string? City = null,
    string? State = null,
    string? Country = null,
    string? PostalCode = null
);

public record PciDssConfigDto(
    string MerchantLevel, // "level_1", "level_2", "level_3", "level_4"
    List<string> ApplicableRequirements,
    string? AssessorCompany = null,
    Dictionary<string, object> CustomSettings = null!
);

public record PciDssEvidenceDto(
    string RequirementId,
    string EvidenceType, // "document", "screenshot", "policy", "procedure"
    string? Title = null,
    string? Description = null,
    byte[]? FileData = null,
    string? FileName = null,
    string? MimeType = null,
    Dictionary<string, string> Metadata = null!
);

public record GdprRequestDetailsDto(
    string? Reason = null,
    List<string>? DataTypes = null, // "personal_info", "transaction_data", "communication_logs"
    string? PreferredFormat = null, // "json", "csv", "pdf"
    bool IncludeThirdPartyData = false,
    Dictionary<string, object> AdditionalInfo = null!
);

public record GdprRequestResultDto(
    string? DataPackageUrl = null,
    DateTime? DataPackageExpiresAt = null,
    List<string>? ProcessedDataTypes = null,
    Dictionary<string, object> Summary = null!
);

public record CompliancePolicyConfigDto(
    List<ComplianceRuleDto> Rules,
    Dictionary<string, object> Parameters = null!,
    List<string>? ApplicableEntities = null, // entity types this policy applies to
    Dictionary<string, string> Settings = null!
);

public record ComplianceRuleDto(
    string RuleId,
    string RuleName,
    string Description,
    string RuleType, // "mandatory", "recommended", "conditional"
    Dictionary<string, object> Criteria,
    Dictionary<string, object> Actions
);

public record ComplianceCheckHistoryDto(
    DateTime Timestamp,
    string Action, // "initiated", "status_changed", "completed", "reviewed"
    string? UserId,
    string? OldValue,
    string? NewValue,
    string? Comments
);

public enum ComplianceCheckType
{
    KYC,
    AML,
    PCI_DSS,
    GDPR,
    Sanctions,
    CreditCheck,
    DocumentVerification,
    IdentityVerification
}

public enum ComplianceStatus
{
    NotStarted,
    InProgress,
    Passed,
    Failed,
    RequiresReview,
    Expired,
    Cancelled
}

public enum GdprRequestType
{
    Access,
    Rectification,
    Erasure,
    Portability,
    Restriction,
    Objection
}
