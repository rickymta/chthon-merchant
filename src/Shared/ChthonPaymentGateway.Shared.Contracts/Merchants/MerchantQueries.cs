using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Merchants;

// ============================================================================
// MERCHANT QUERY CONTRACTS
// ============================================================================

// Get Merchant by ID Query
public record GetMerchantByIdQuery(
    string MerchantId
) : IQuery<GetMerchantByIdResponse>;

public record GetMerchantByIdResponse(
    string MerchantId,
    string Status,
    BusinessInfoReadDto BusinessInfo,
    ContactInfoReadDto ContactInfo,
    BankingInfoReadDto BankingInfo,
    ComplianceStatusDto ComplianceStatus,
    RiskProfileReadDto RiskProfile,
    List<PaymentMethodReadDto> PaymentMethods,
    List<WebhookEndpointReadDto> WebhookEndpoints,
    SettlementConfigReadDto SettlementConfig,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? LastActiveAt,
    Dictionary<string, string> Metadata
);

// Search Merchants Query
public record SearchMerchantsQuery(
    string? BusinessName = null,
    string? Status = null,
    string? RiskLevel = null,
    string? Industry = null,
    string? Country = null,
    DateTime? CreatedAfter = null,
    DateTime? CreatedBefore = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 20,
    string? SortBy = null,
    bool SortDescending = true
) : IQuery<SearchMerchantsResponse>;

public record SearchMerchantsResponse(
    List<MerchantSummaryDto> Merchants,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages,
    bool HasNextPage,
    bool HasPreviousPage,
    MerchantSearchMetrics Metrics
);

public record MerchantSummaryDto(
    string MerchantId,
    string BusinessName,
    string Status,
    string RiskLevel,
    string Industry,
    string Country,
    DateTime CreatedAt,
    DateTime? LastActiveAt,
    int TotalTransactions,
    decimal TotalVolume,
    string Currency
);

public record MerchantSearchMetrics(
    int TotalMerchants,
    Dictionary<string, int> StatusBreakdown,
    Dictionary<string, int> RiskLevelBreakdown,
    Dictionary<string, int> IndustryBreakdown,
    Dictionary<string, int> CountryBreakdown
);

// Get Merchant KYC Status Query
public record GetMerchantKycStatusQuery(
    string MerchantId
) : IQuery<GetMerchantKycStatusResponse>;

public record GetMerchantKycStatusResponse(
    string MerchantId,
    string OverallStatus, // "pending", "in_review", "approved", "rejected"
    List<KycDocumentStatusDto> DocumentStatuses,
    List<KycRequirementDto> Requirements,
    DateTime? LastSubmissionAt,
    DateTime? LastReviewAt,
    string? ReviewNotes,
    List<string> NextSteps
);

public record KycDocumentStatusDto(
    string DocumentType,
    string Status,
    string? RejectionReason,
    DateTime? SubmittedAt,
    DateTime? ReviewedAt,
    DateTime? ExpiresAt,
    bool IsRequired
);

public record KycRequirementDto(
    string RequirementType,
    string Description,
    bool IsRequired,
    bool IsSatisfied,
    DateTime? DeadlineDate,
    List<string> AcceptableDocuments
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
    List<MerchantAnalyticsDataPoint> DataPoints,
    MerchantAnalyticsSummary Summary
);

public record MerchantAnalyticsDataPoint(
    DateTime Date,
    int TransactionCount,
    decimal GrossVolume,
    decimal NetVolume,
    decimal Fees,
    decimal Refunds,
    decimal Chargebacks,
    decimal SuccessRate,
    Dictionary<string, int> PaymentMethodBreakdown,
    Dictionary<string, decimal> RevenueByMethod
);

public record MerchantAnalyticsSummary(
    int TotalTransactions,
    decimal TotalGrossVolume,
    decimal TotalNetVolume,
    decimal TotalFees,
    decimal TotalRefunds,
    decimal TotalChargebacks,
    decimal OverallSuccessRate,
    decimal AverageTransactionValue,
    string TopPaymentMethod,
    decimal GrowthRate,
    Dictionary<string, decimal> RevenueByPaymentMethod
);

// Get Merchant Settlement History Query
public record GetMerchantSettlementHistoryQuery(
    string MerchantId,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? Status = null,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<GetMerchantSettlementHistoryResponse>;

public record GetMerchantSettlementHistoryResponse(
    string MerchantId,
    List<SettlementReadDto> Settlements,
    int TotalCount,
    int PageNumber,
    int PageSize,
    SettlementMetrics Metrics
);

public record SettlementReadDto(
    string SettlementId,
    string Status,
    decimal GrossAmount,
    decimal Fees,
    decimal NetAmount,
    string Currency,
    DateTime SettlementDate,
    DateTime? ProcessedDate,
    int TransactionCount,
    string? BankReference,
    Dictionary<string, object> Details
);

public record SettlementMetrics(
    decimal TotalSettlements,
    decimal AverageSettlement,
    decimal TotalFees,
    int PendingCount,
    decimal PendingAmount,
    Dictionary<string, int> StatusBreakdown
);

// Get Merchant Risk Assessment Query
public record GetMerchantRiskAssessmentQuery(
    string MerchantId
) : IQuery<GetMerchantRiskAssessmentResponse>;

public record GetMerchantRiskAssessmentResponse(
    string MerchantId,
    string CurrentRiskLevel,
    decimal RiskScore,
    DateTime LastAssessmentDate,
    List<RiskFactorDto> RiskFactors,
    List<RiskRecommendationDto> Recommendations,
    RiskTrendsDto Trends,
    Dictionary<string, object> Metrics
);

public record RiskFactorDto(
    string Factor,
    string Impact, // "positive", "negative", "neutral"
    decimal Weight,
    string Description,
    DateTime DetectedAt
);

public record RiskRecommendationDto(
    string Type,
    string Title,
    string Description,
    string Priority, // "high", "medium", "low"
    List<string> Actions,
    DateTime CreatedAt
);

public record RiskTrendsDto(
    List<RiskTrendDataPoint> TrendData,
    string Direction, // "improving", "stable", "worsening"
    decimal ChangeRate
);

public record RiskTrendDataPoint(
    DateTime Date,
    decimal RiskScore,
    string RiskLevel,
    List<string> Factors
);

// Get Merchant Compliance Status Query
public record GetMerchantComplianceStatusQuery(
    string MerchantId
) : IQuery<GetMerchantComplianceStatusResponse>;

public record GetMerchantComplianceStatusResponse(
    string MerchantId,
    string OverallStatus,
    List<ComplianceCheckDto> ComplianceChecks,
    List<ComplianceRequirementDto> Requirements,
    DateTime LastReviewDate,
    DateTime? NextReviewDate,
    Dictionary<string, object> ComplianceScores
);

public record ComplianceCheckDto(
    string CheckType,
    string Status, // "passed", "failed", "pending", "not_applicable"
    DateTime? LastChecked,
    string? Notes,
    List<string> Issues
);

public record ComplianceRequirementDto(
    string Requirement,
    string Status,
    DateTime? DueDate,
    bool IsOverdue,
    string Description,
    List<string> Actions
);

// Get Merchant Transaction Limits Query
public record GetMerchantTransactionLimitsQuery(
    string MerchantId
) : IQuery<GetMerchantTransactionLimitsResponse>;

public record GetMerchantTransactionLimitsResponse(
    string MerchantId,
    TransactionLimitsDto CurrentLimits,
    TransactionUsageDto CurrentUsage,
    List<LimitAdjustmentDto> RecentAdjustments,
    DateTime LastUpdated
);

public record TransactionLimitsDto(
    decimal SingleTransactionLimit,
    decimal DailyLimit,
    decimal WeeklyLimit,
    decimal MonthlyLimit,
    string Currency,
    Dictionary<string, decimal> PaymentMethodLimits
);

public record TransactionUsageDto(
    decimal TodayUsage,
    decimal WeekUsage,
    decimal MonthUsage,
    DateTime ResetDate,
    Dictionary<string, decimal> UsageByPaymentMethod
);

public record LimitAdjustmentDto(
    string AdjustmentId,
    string LimitType,
    decimal PreviousValue,
    decimal NewValue,
    string Reason,
    DateTime AdjustedAt,
    string AdjustedBy
);

// ============================================================================
// SUPPORTING READ DATA TRANSFER OBJECTS
// ============================================================================

public record BusinessInfoReadDto(
    string BusinessName,
    string LegalName,
    string BusinessType,
    string Industry,
    string Website,
    string Description,
    AddressReadDto BusinessAddress,
    string TaxId,
    string? RegistrationNumber,
    DateTime? IncorporationDate
);

public record ContactInfoReadDto(
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string Position,
    AddressReadDto? Address,
    bool IsVerified
);

public record BankingInfoReadDto(
    string BankName,
    string AccountHolderName,
    string Last4,
    string AccountType,
    string Currency,
    AddressReadDto BankAddress,
    bool IsVerified,
    DateTime? VerifiedAt
);

public record ComplianceStatusDto(
    string Status,
    DateTime LastReviewDate,
    DateTime? NextReviewDate,
    List<string> CompletedRequirements,
    List<string> PendingRequirements,
    Dictionary<string, bool> Flags
);

public record RiskProfileReadDto(
    string RiskLevel,
    decimal RiskScore,
    TransactionLimitsDto Limits,
    List<string> RestrictedCountries,
    List<RiskRuleReadDto> ActiveRules,
    DateTime LastAssessmentDate
);

public record RiskRuleReadDto(
    string RuleId,
    string Name,
    string Description,
    bool IsActive,
    DateTime CreatedAt
);

public record PaymentMethodReadDto(
    string Type,
    string Gateway,
    string Status,
    List<string> SupportedCurrencies,
    decimal? MinAmount,
    decimal? MaxAmount,
    DateTime ConfiguredAt,
    Dictionary<string, object> Configuration
);

public record WebhookEndpointReadDto(
    string EndpointId,
    string Url,
    List<string> Events,
    string Status,
    DateTime CreatedAt,
    DateTime? LastDeliveryAt,
    int SuccessCount,
    int FailureCount
);

public record SettlementConfigReadDto(
    string Schedule,
    string Currency,
    decimal MinimumAmount,
    int DelayDays,
    bool AutoSettle,
    List<string> SettlementDays,
    DateTime LastUpdated
);

public record AddressReadDto(
    string Line1,
    string? Line2,
    string City,
    string State,
    string PostalCode,
    string Country,
    string? Region
);
