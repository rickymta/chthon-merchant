using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Merchants;

// ============================================================================
// MERCHANT COMMAND CONTRACTS
// ============================================================================

// Register Merchant Command
public record RegisterMerchantCommand(
    string MerchantId,
    BusinessInfoDto BusinessInfo,
    ContactInfoDto ContactInfo,
    BankingInfoDto BankingInfo,
    ComplianceInfoDto ComplianceInfo,
    Dictionary<string, string> Metadata = null!
) : ICommand<RegisterMerchantResponse>;

public record RegisterMerchantResponse(
    string MerchantId,
    string Status,
    string OnboardingId,
    DateTime CreatedAt,
    List<string> RequiredDocuments,
    string NextStep,
    Dictionary<string, string> Metadata
);

// Update Merchant Profile Command
public record UpdateMerchantProfileCommand(
    string MerchantId,
    BusinessInfoDto? BusinessInfo = null,
    ContactInfoDto? ContactInfo = null,
    BankingInfoDto? BankingInfo = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateMerchantProfileResponse>;

public record UpdateMerchantProfileResponse(
    string MerchantId,
    DateTime UpdatedAt,
    List<string> ChangedFields,
    bool RequiresVerification
);

// Submit KYC Documents Command
public record SubmitKycDocumentsCommand(
    string MerchantId,
    List<KycDocumentDto> Documents,
    Dictionary<string, string> Metadata = null!
) : ICommand<SubmitKycDocumentsResponse>;

public record SubmitKycDocumentsResponse(
    string MerchantId,
    string SubmissionId,
    DateTime SubmittedAt,
    List<DocumentStatusDto> DocumentStatuses,
    string ReviewStatus,
    DateTime? EstimatedReviewDate
);

// Configure Payment Methods Command
public record ConfigurePaymentMethodsCommand(
    string MerchantId,
    List<PaymentMethodConfigDto> PaymentMethods,
    Dictionary<string, string> Metadata = null!
) : ICommand<ConfigurePaymentMethodsResponse>;

public record ConfigurePaymentMethodsResponse(
    string MerchantId,
    List<PaymentMethodStatusDto> ConfiguredMethods,
    DateTime UpdatedAt,
    List<string> Errors
);

// Setup Webhook Endpoints Command
public record SetupWebhookEndpointsCommand(
    string MerchantId,
    List<WebhookEndpointDto> Endpoints,
    Dictionary<string, string> Metadata = null!
) : ICommand<SetupWebhookEndpointsResponse>;

public record SetupWebhookEndpointsResponse(
    string MerchantId,
    List<WebhookEndpointStatusDto> EndpointStatuses,
    DateTime ConfiguredAt
);

// Update Risk Profile Command
public record UpdateRiskProfileCommand(
    string MerchantId,
    RiskProfileDto RiskProfile,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateRiskProfileResponse>;

public record UpdateRiskProfileResponse(
    string MerchantId,
    string PreviousRiskLevel,
    string NewRiskLevel,
    DateTime UpdatedAt,
    List<string> ChangedSettings
);

// Suspend Merchant Command
public record SuspendMerchantCommand(
    string MerchantId,
    string Reason,
    DateTime? SuspensionEndDate = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<SuspendMerchantResponse>;

public record SuspendMerchantResponse(
    string MerchantId,
    string Status,
    DateTime SuspendedAt,
    DateTime? SuspensionEndDate,
    string Reason
);

// Activate Merchant Command
public record ActivateMerchantCommand(
    string MerchantId,
    Dictionary<string, string> Metadata = null!
) : ICommand<ActivateMerchantResponse>;

public record ActivateMerchantResponse(
    string MerchantId,
    string Status,
    DateTime ActivatedAt,
    List<string> EnabledFeatures
);

// Update Settlement Configuration Command
public record UpdateSettlementConfigCommand(
    string MerchantId,
    SettlementConfigDto SettlementConfig,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdateSettlementConfigResponse>;

public record UpdateSettlementConfigResponse(
    string MerchantId,
    DateTime UpdatedAt,
    string PreviousSchedule,
    string NewSchedule,
    List<string> ChangedSettings
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS FOR COMMANDS
// ============================================================================

public record BusinessInfoDto(
    string BusinessName,
    string LegalName,
    string BusinessType, // "corporation", "llc", "partnership", "sole_proprietorship"
    string Industry,
    string Website,
    string Description,
    AddressDto BusinessAddress,
    string TaxId,
    string? RegistrationNumber = null,
    DateTime? IncorporationDate = null,
    Dictionary<string, string> Metadata = null!
);

public record ContactInfoDto(
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string Position,
    AddressDto? Address = null,
    DateTime? DateOfBirth = null,
    string? SocialSecurityNumber = null,
    Dictionary<string, string> Metadata = null!
);

public record BankingInfoDto(
    string BankName,
    string AccountHolderName,
    string AccountNumber,
    string RoutingNumber,
    string AccountType, // "checking", "savings"
    string Currency,
    AddressDto BankAddress,
    string? SwiftCode = null,
    string? Iban = null,
    Dictionary<string, string> Metadata = null!
);

public record ComplianceInfoDto(
    bool AgreedToTerms,
    DateTime TermsAgreedAt,
    string TermsVersion,
    bool AmlCompliant,
    List<string> BusinessLicenses,
    List<string> RegulatoryRestrictions,
    Dictionary<string, bool> ComplianceFlags,
    Dictionary<string, string> Metadata = null!
);

public record AddressDto(
    string Line1,
    string? Line2,
    string City,
    string State,
    string PostalCode,
    string Country,
    string? Region = null
);

public record KycDocumentDto(
    string DocumentType, // "passport", "drivers_license", "business_license", etc.
    string DocumentUrl,
    string FileName,
    string MimeType,
    DateTime UploadedAt,
    Dictionary<string, string> Metadata = null!
);

public record DocumentStatusDto(
    string DocumentType,
    string Status, // "pending", "approved", "rejected", "expired"
    string? RejectionReason = null,
    DateTime? ReviewedAt = null,
    DateTime? ExpiresAt = null
);

public record PaymentMethodConfigDto(
    string Type, // "card", "bank_transfer", "digital_wallet"
    string Gateway, // "stripe", "paypal", "adyen"
    bool Enabled,
    Dictionary<string, object> Configuration,
    List<string> SupportedCurrencies,
    decimal? MinAmount = null,
    decimal? MaxAmount = null,
    Dictionary<string, string> Metadata = null!
);

public record PaymentMethodStatusDto(
    string Type,
    string Gateway,
    string Status, // "active", "inactive", "error"
    DateTime ConfiguredAt,
    string? ErrorMessage = null,
    List<string>? SupportedCurrencies = null
);

public record WebhookEndpointDto(
    string Url,
    List<string> Events,
    string Secret,
    bool Enabled,
    Dictionary<string, string> Headers = null!,
    Dictionary<string, string> Metadata = null!
);

public record WebhookEndpointStatusDto(
    string EndpointId,
    string Url,
    string Status, // "active", "inactive", "error"
    DateTime LastDeliveryAt,
    int SuccessfulDeliveries,
    int FailedDeliveries,
    string? LastError = null
);

public record RiskProfileDto(
    string RiskLevel, // "low", "medium", "high"
    decimal TransactionLimit,
    decimal DailyLimit,
    decimal MonthlyLimit,
    bool RequireManualReview,
    List<string> RestrictedCountries,
    List<RiskRuleDto> CustomRules,
    Dictionary<string, object> Settings,
    Dictionary<string, string> Metadata = null!
);

public record RiskRuleDto(
    string RuleId,
    string Name,
    string Condition,
    string Action, // "allow", "block", "review"
    bool Enabled,
    Dictionary<string, object> Parameters
);

public record SettlementConfigDto(
    string Schedule, // "daily", "weekly", "monthly", "on_demand"
    string Currency,
    decimal MinimumAmount,
    int DelayDays,
    bool AutoSettle,
    List<string> SettlementDays, // For weekly: ["monday", "friday"]
    Dictionary<string, object> Configuration,
    Dictionary<string, string> Metadata = null!
);
