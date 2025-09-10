using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Contracts.Payments;

// ============================================================================
// PAYMENT COMMAND CONTRACTS
// ============================================================================

// Process Payment Command
public record ProcessPaymentCommand(
    string PaymentId,
    string MerchantId,
    string OrderId,
    decimal Amount,
    string Currency,
    PaymentMethodDto PaymentMethod,
    CustomerPaymentInfoDto Customer,
    BillingAddressDto BillingAddress,
    PaymentOptionsDto Options,
    Dictionary<string, string> Metadata
) : ICommand<ProcessPaymentResponse>;

public record ProcessPaymentResponse(
    string PaymentId,
    string Status,
    string TransactionId,
    decimal Amount,
    string Currency,
    DateTime ProcessedAt,
    PaymentGatewayResponseDto GatewayResponse,
    string? FailureReason,
    string? NextAction,
    Dictionary<string, string> Metadata
);

// Capture Payment Command (for two-step payments)
public record CapturePaymentCommand(
    string PaymentId,
    decimal? Amount = null, // Partial capture if specified
    string? Reason = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<CapturePaymentResponse>;

public record CapturePaymentResponse(
    string PaymentId,
    string Status,
    decimal CapturedAmount,
    string Currency,
    DateTime CapturedAt,
    string? FailureReason
);

// Refund Payment Command
public record RefundPaymentCommand(
    string PaymentId,
    decimal Amount,
    string Reason,
    bool IsPartialRefund,
    string? RefundReference = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<RefundPaymentResponse>;

public record RefundPaymentResponse(
    string RefundId,
    string PaymentId,
    string Status,
    decimal RefundAmount,
    string Currency,
    DateTime ProcessedAt,
    string? FailureReason,
    string RefundReference
);

// Cancel Payment Command
public record CancelPaymentCommand(
    string PaymentId,
    string Reason,
    Dictionary<string, string> Metadata = null!
) : ICommand<CancelPaymentResponse>;

public record CancelPaymentResponse(
    string PaymentId,
    string Status,
    DateTime CancelledAt,
    string Reason
);

// Retry Failed Payment Command
public record RetryPaymentCommand(
    string PaymentId,
    PaymentMethodDto? NewPaymentMethod = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<RetryPaymentResponse>;

public record RetryPaymentResponse(
    string PaymentId,
    string NewTransactionId,
    string Status,
    DateTime RetriedAt,
    int RetryAttempt,
    string? FailureReason
);

// Update Payment Status Command (webhook handling)
public record UpdatePaymentStatusCommand(
    string PaymentId,
    string NewStatus,
    string GatewayTransactionId,
    PaymentGatewayResponseDto GatewayResponse,
    DateTime StatusChangedAt,
    Dictionary<string, string> Metadata = null!
) : ICommand<UpdatePaymentStatusResponse>;

public record UpdatePaymentStatusResponse(
    string PaymentId,
    string PreviousStatus,
    string NewStatus,
    DateTime UpdatedAt,
    bool StatusChanged
);

// Create Payment Intent Command (3D Secure, etc.)
public record CreatePaymentIntentCommand(
    string MerchantId,
    string OrderId,
    decimal Amount,
    string Currency,
    PaymentMethodDto PaymentMethod,
    CustomerPaymentInfoDto Customer,
    PaymentOptionsDto Options,
    Dictionary<string, string> Metadata = null!
) : ICommand<CreatePaymentIntentResponse>;

public record CreatePaymentIntentResponse(
    string PaymentIntentId,
    string PaymentId,
    string Status,
    string ClientSecret,
    AuthenticationRequirementDto? AuthenticationRequired,
    DateTime ExpiresAt,
    Dictionary<string, string> Metadata
);

// Confirm Payment Intent Command
public record ConfirmPaymentIntentCommand(
    string PaymentIntentId,
    string? AuthenticationResult = null,
    Dictionary<string, string> Metadata = null!
) : ICommand<ConfirmPaymentIntentResponse>;

public record ConfirmPaymentIntentResponse(
    string PaymentIntentId,
    string PaymentId,
    string Status,
    DateTime ConfirmedAt,
    string? FailureReason
);

// ============================================================================
// SUPPORTING DATA TRANSFER OBJECTS
// ============================================================================

public record PaymentMethodDto(
    string Type, // "card", "bank_transfer", "digital_wallet", "crypto"
    CardDetailsDto? Card = null,
    BankTransferDetailsDto? BankTransfer = null,
    DigitalWalletDetailsDto? DigitalWallet = null,
    CryptoDetailsDto? Crypto = null,
    Dictionary<string, string> Metadata = null!
);

public record CardDetailsDto(
    string Number,
    int ExpiryMonth,
    int ExpiryYear,
    string Cvv,
    string CardholderName,
    string? Brand = null,
    string? Last4 = null,
    string? Fingerprint = null,
    bool IsDebit = false
);

public record BankTransferDetailsDto(
    string BankCode,
    string AccountNumber,
    string AccountHolderName,
    string? RoutingNumber = null,
    string? Iban = null,
    string? SwiftCode = null
);

public record DigitalWalletDetailsDto(
    string Provider, // "paypal", "apple_pay", "google_pay", "samsung_pay"
    string WalletToken,
    string? Email = null,
    string? Phone = null
);

public record CryptoDetailsDto(
    string Currency, // "BTC", "ETH", "USDC", etc.
    string WalletAddress,
    string? Network = null
);

public record CustomerPaymentInfoDto(
    string CustomerId,
    string Email,
    string? Phone = null,
    string FirstName = "",
    string LastName = "",
    DateTime? DateOfBirth = null,
    string? IpAddress = null,
    string? UserAgent = null,
    Dictionary<string, string> Metadata = null!
);

public record BillingAddressDto(
    string Line1,
    string? Line2,
    string City,
    string State,
    string PostalCode,
    string Country,
    string? CompanyName = null
);

public record PaymentOptionsDto(
    string? Gateway = null, // Preferred gateway: "stripe", "paypal", "adyen"
    bool SavePaymentMethod = false,
    bool RequireAuthentication = false,
    string? Description = null,
    string? StatementDescriptor = null,
    DateTime? ExpiresAt = null,
    Dictionary<string, string> CustomFields = null!
);

public record PaymentGatewayResponseDto(
    string Gateway,
    string TransactionId,
    string Status,
    string? ResponseCode = null,
    string? ResponseMessage = null,
    decimal? ProcessingFee = null,
    string? AvsResult = null,
    string? CvvResult = null,
    RiskAssessmentDto? RiskAssessment = null,
    DateTime ProcessedAt = default,
    Dictionary<string, object> RawResponse = null!
);

public record RiskAssessmentDto(
    decimal RiskScore,
    string RiskLevel, // "low", "medium", "high"
    List<string> RiskFactors,
    string? RecommendedAction = null
);

public record AuthenticationRequirementDto(
    string Type, // "3ds", "otp", "biometric"
    string RedirectUrl,
    string? ChallengeType = null,
    Dictionary<string, string> Parameters = null!
);
