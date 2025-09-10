using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Disputes;

// ============================================================================
// DISPUTE COMMAND CONTRACTS
// ============================================================================

// Create Dispute Command
public record CreateDisputeCommand(
    string DisputeId,
    string TransactionId,
    string MerchantId,
    string DisputeType, // "chargeback", "retrieval_request", "pre_arbitration", "arbitration"
    string ReasonCode,
    decimal DisputeAmount,
    string Currency,
    DateTime DisputeDate,
    DateTime ResponseDueDate,
    DisputeDetailsDto Details,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateDisputeResponse>;

public record CreateDisputeResponse(
    string DisputeId,
    string TransactionId,
    string Status,
    decimal DisputeAmount,
    string Currency,
    DateTime ResponseDueDate,
    DateTime CreatedAt
);

// Submit Dispute Response Command
public record SubmitDisputeResponseCommand(
    string DisputeId,
    DisputeResponseType ResponseType, // "accept", "challenge", "partial_accept"
    decimal? AcceptedAmount = null,
    List<DisputeEvidenceDto> Evidence = null!,
    string? ResponseNote = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<SubmitDisputeResponseResponse>;

public record SubmitDisputeResponseResponse(
    string DisputeId,
    string ResponseId,
    string ResponseType,
    decimal? AcceptedAmount,
    DateTime SubmittedAt,
    string Status,
    DateTime? NextActionDate
);

// Upload Dispute Evidence Command
public record UploadDisputeEvidenceCommand(
    string DisputeId,
    List<DisputeEvidenceDto> Evidence,
    string? Notes = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UploadDisputeEvidenceResponse>;

public record UploadDisputeEvidenceResponse(
    string DisputeId,
    List<string> EvidenceIds,
    DateTime UploadedAt,
    string Status
);

// Accept Dispute Command
public record AcceptDisputeCommand(
    string DisputeId,
    decimal? AcceptedAmount = null,
    string? AcceptanceReason = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<AcceptDisputeResponse>;

public record AcceptDisputeResponse(
    string DisputeId,
    decimal AcceptedAmount,
    string Currency,
    DateTime AcceptedAt,
    string Status,
    string? RefundTransactionId
);

// Challenge Dispute Command
public record ChallengeDisputeCommand(
    string DisputeId,
    List<DisputeEvidenceDto> Evidence,
    string ChallengeReason,
    Dictionary<string, string> Metadata = null!
) : ICommand<ChallengeDisputeResponse>;

public record ChallengeDisputeResponse(
    string DisputeId,
    string ChallengeId,
    DateTime ChallengedAt,
    string Status,
    DateTime? ResponseDeadline
);

// Update Dispute Status Command
public record UpdateDisputeStatusCommand(
    string DisputeId,
    string NewStatus,
    string? StatusReason = null,
    string? ExternalReference = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateDisputeStatusResponse>;

public record UpdateDisputeStatusResponse(
    string DisputeId,
    string Status,
    string? StatusReason,
    DateTime UpdatedAt
);

// Create Chargeback Command
public record CreateChargebackCommand(
    string ChargebackId,
    string DisputeId,
    string TransactionId,
    decimal ChargebackAmount,
    string Currency,
    string ReasonCode,
    DateTime ChargebackDate,
    string? ExternalReference = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreateChargebackResponse>;

public record CreateChargebackResponse(
    string ChargebackId,
    string DisputeId,
    decimal ChargebackAmount,
    string Currency,
    DateTime ChargebackDate,
    string Status
);

// Process Chargeback Reversal Command
public record ProcessChargebackReversalCommand(
    string ChargebackId,
    decimal ReversalAmount,
    string ReversalReason,
    string? ExternalReference = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<ProcessChargebackReversalResponse>;

public record ProcessChargebackReversalResponse(
    string ReversalId,
    string ChargebackId,
    decimal ReversalAmount,
    string Currency,
    DateTime ProcessedAt,
    string Status
);

// ============================================================================
// DISPUTE QUERY CONTRACTS
// ============================================================================

// Get Dispute Query
public record GetDisputeQuery(
    string DisputeId
) : IQuery<GetDisputeResponse>;

public record GetDisputeResponse(
    string DisputeId,
    string TransactionId,
    string MerchantId,
    string MerchantName,
    string DisputeType,
    string ReasonCode,
    string ReasonDescription,
    decimal DisputeAmount,
    string Currency,
    string Status,
    DateTime DisputeDate,
    DateTime ResponseDueDate,
    DisputeDetailsReadDto Details,
    List<DisputeEvidenceReadDto> Evidence,
    List<DisputeResponseReadDto> Responses,
    List<DisputeTimelineDto> Timeline,
    DateTime CreatedAt,
    DateTime? ResolvedAt,
    Dictionary<string, string> Metadata
);

// Search Disputes Query
public record SearchDisputesQuery(
    string? MerchantId = null,
    string? Status = null,
    string? DisputeType = null,
    string? ReasonCode = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    decimal? MinAmount = null,
    decimal? MaxAmount = null,
    bool? ResponseRequired = null,
    int PageNumber = 1,
    int PageSize = 20
) : IQuery<SearchDisputesResponse>;

public record SearchDisputesResponse(
    List<DisputeSummaryDto> Disputes,
    int TotalCount,
    int PageNumber,
    int PageSize,
    DisputeSearchMetrics Metrics
);

public record DisputeSummaryDto(
    string DisputeId,
    string TransactionId,
    string MerchantId,
    string MerchantName,
    string DisputeType,
    string ReasonCode,
    decimal DisputeAmount,
    string Currency,
    string Status,
    DateTime DisputeDate,
    DateTime? ResponseDueDate,
    bool ResponseRequired,
    int DaysRemaining,
    DateTime CreatedAt
);

public record DisputeSearchMetrics(
    decimal TotalDisputeAmount,
    int TotalDisputes,
    Dictionary<string, int> StatusBreakdown,
    Dictionary<string, int> TypeBreakdown,
    Dictionary<string, int> ReasonCodeBreakdown,
    int ResponsesRequired,
    int OverdueResponses
);

// Get Dispute Analytics Query
public record GetDisputeAnalyticsQuery(
    string? MerchantId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string GroupBy = "Day"
) : IQuery<GetDisputeAnalyticsResponse>;

public record GetDisputeAnalyticsResponse(
    List<DisputeAnalyticsDataPoint> DataPoints,
    DisputeAnalyticsSummary Summary,
    DateTime FromDate,
    DateTime ToDate,
    string GroupBy
);

public record DisputeAnalyticsDataPoint(
    DateTime Date,
    int TotalDisputes,
    decimal TotalAmount,
    int NewDisputes,
    int ResolvedDisputes,
    int WonDisputes,
    int LostDisputes,
    decimal WinRate,
    Dictionary<string, int> TypeBreakdown
);

public record DisputeAnalyticsSummary(
    int TotalDisputes,
    decimal TotalAmount,
    decimal WinRate,
    decimal AverageDisputeAmount,
    int AverageResolutionDays,
    Dictionary<string, decimal> ReasonCodeDistribution,
    Dictionary<string, decimal> OutcomeBreakdown,
    decimal DisputeRate // disputes per transaction
);

// Get Chargeback Details Query
public record GetChargebackDetailsQuery(
    string ChargebackId
) : IQuery<GetChargebackDetailsResponse>;

public record GetChargebackDetailsResponse(
    string ChargebackId,
    string DisputeId,
    string TransactionId,
    string MerchantId,
    decimal ChargebackAmount,
    string Currency,
    string ReasonCode,
    DateTime ChargebackDate,
    string Status,
    string? ExternalReference,
    List<ChargebackReversalDto> Reversals,
    DateTime CreatedAt,
    Dictionary<string, string> Metadata
);

// Get Dispute Evidence Query
public record GetDisputeEvidenceQuery(
    string DisputeId
) : IQuery<GetDisputeEvidenceResponse>;

public record GetDisputeEvidenceResponse(
    string DisputeId,
    List<DisputeEvidenceReadDto> Evidence,
    DateTime LastUpdated,
    bool IsComplete,
    List<string> RequiredEvidenceTypes,
    List<string> MissingEvidence
);

// Get Merchant Dispute Summary Query
public record GetMerchantDisputeSummaryQuery(
    string MerchantId,
    DateTime? FromDate = null,
    DateTime? ToDate = null
) : IQuery<GetMerchantDisputeSummaryResponse>;

public record GetMerchantDisputeSummaryResponse(
    string MerchantId,
    string MerchantName,
    DateTime FromDate,
    DateTime ToDate,
    MerchantDisputeMetrics Metrics,
    List<DisputeTrendDto> Trends,
    List<string> Recommendations
);

public record MerchantDisputeMetrics(
    int TotalDisputes,
    decimal TotalAmount,
    decimal DisputeRate,
    decimal WinRate,
    int ActiveDisputes,
    int OverdueResponses,
    decimal AverageResolutionDays,
    Dictionary<string, int> TopReasonCodes
);

public record DisputeTrendDto(
    DateTime Period,
    int DisputeCount,
    decimal DisputeAmount,
    decimal DisputeRate,
    decimal WinRate
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record DisputeDetailsDto(
    string ReasonDescription,
    string? CardholderName = null,
    string? LastFourDigits = null,
    DateTime? TransactionDate = null,
    string? NetworkReference = null,
    string? AcquirerReference = null,
    Dictionary<string, object> AdditionalInfo = null!
);

public record DisputeDetailsReadDto(
    string ReasonDescription,
    string? CardholderName,
    string? LastFourDigits,
    DateTime? TransactionDate,
    string? NetworkReference,
    string? AcquirerReference,
    Dictionary<string, object> AdditionalInfo
);

public record DisputeEvidenceDto(
    string EvidenceType, // "receipt", "invoice", "shipping_proof", "communication", "customer_signature", "refund_proof"
    string? Title = null,
    string? Description = null,
    string? FileUrl = null,
    byte[]? FileData = null,
    string? FileName = null,
    string? MimeType = null,
    Dictionary<string, string> Metadata = null!
);

public record DisputeEvidenceReadDto(
    string EvidenceId,
    string EvidenceType,
    string? Title,
    string? Description,
    string? FileUrl,
    string? FileName,
    string? MimeType,
    DateTime UploadedAt,
    Dictionary<string, string> Metadata
);

public record DisputeResponseReadDto(
    string ResponseId,
    string ResponseType, // "accept", "challenge", "partial_accept"
    decimal? AcceptedAmount,
    string? ResponseNote,
    DateTime SubmittedAt,
    string Status,
    DateTime? ProcessedAt
);

public record DisputeTimelineDto(
    string EventType, // "created", "response_submitted", "evidence_uploaded", "status_changed", "resolved"
    string Description,
    DateTime Timestamp,
    string? UserId,
    Dictionary<string, object> Details
);

public record ChargebackReversalDto(
    string ReversalId,
    decimal ReversalAmount,
    string Currency,
    string ReversalReason,
    DateTime ProcessedAt,
    string Status,
    string? ExternalReference
);

public enum DisputeResponseType
{
    Accept,
    Challenge,
    PartialAccept
}

public enum DisputeStatus
{
    Open,
    UnderReview,
    ResponseSubmitted,
    EvidenceRequired,
    ChallengeSubmitted,
    Won,
    Lost,
    Accepted,
    Expired,
    Cancelled
}

public enum DisputeType
{
    Chargeback,
    RetrievalRequest,
    PreArbitration,
    Arbitration,
    Fraud,
    Authorization,
    ProcessingError
}
