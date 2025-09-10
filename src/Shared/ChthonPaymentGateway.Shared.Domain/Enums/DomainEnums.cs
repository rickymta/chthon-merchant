namespace ChthonPaymentGateway.Shared.Domain.Enums;

// ============================================================================
// ORDER ENUMS
// ============================================================================
public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    Processing = 2,
    PaymentRequested = 3,
    PaymentAuthorized = 4,
    PaymentCaptured = 5,
    Completed = 6,
    Cancelled = 7,
    Failed = 8,
    Expired = 9,
    Refunded = 10,
    PartiallyRefunded = 11
}

// ============================================================================
// PAYMENT ENUMS
// ============================================================================
public enum PaymentStatus
{
    Pending = 0,
    Authorized = 1,
    Captured = 2,
    Failed = 3,
    Cancelled = 4,
    Expired = 5,
    Refunded = 6,
    PartiallyRefunded = 7,
    Voided = 8,
    Declined = 9,
    RequiresAction = 10,
    Processing = 11
}

public enum PaymentMethod
{
    CreditCard = 0,
    DebitCard = 1,
    BankTransfer = 2,
    DigitalWallet = 3,
    Cryptocurrency = 4,
    PayPal = 5,
    ApplePay = 6,
    GooglePay = 7,
    AliPay = 8,
    WeChat = 9,
    BuyNowPayLater = 10,
    Cash = 11,
    Check = 12,
    DirectDebit = 13,
    QRCode = 14
}

public enum TransactionType
{
    Authorization = 0,
    Capture = 1,
    Sale = 2,
    Refund = 3,
    Void = 4,
    Reversal = 5,
    PreAuth = 6,
    Chargeback = 7,
    ChargebackReversal = 8,
    Fee = 9,
    Adjustment = 10
}

// ============================================================================
// MERCHANT ENUMS
// ============================================================================
public enum MerchantStatus
{
    Pending = 0,
    Active = 1,
    Suspended = 2,
    Inactive = 3,
    Closed = 4,
    UnderReview = 5,
    Rejected = 6
}

public enum MerchantType
{
    Individual = 0,
    Business = 1,
    Enterprise = 2,
    NonProfit = 3,
    Government = 4
}

// ============================================================================
// WALLET ENUMS
// ============================================================================
public enum WalletStatus
{
    Active = 0,
    Inactive = 1,
    Suspended = 2,
    Frozen = 3,
    Closed = 4
}

public enum WalletTransactionType
{
    Credit = 0,
    Debit = 1,
    Hold = 2,
    Release = 3,
    Transfer = 4,
    Fee = 5,
    Reversal = 6,
    Adjustment = 7
}

// ============================================================================
// SETTLEMENT ENUMS
// ============================================================================
public enum SettlementStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4,
    Rejected = 5
}

public enum SettlementType
{
    Standard = 0,
    Express = 1,
    Instant = 2,
    Manual = 3
}

// ============================================================================
// DISPUTE ENUMS
// ============================================================================
public enum DisputeStatus
{
    Open = 0,
    NeedsResponse = 1,
    UnderReview = 2,
    ChargedBack = 3,
    Won = 4,
    Lost = 5,
    WarningClosed = 6,
    Expired = 7
}

public enum DisputeReason
{
    Fraudulent = 0,
    Unrecognized = 1,
    Duplicate = 2,
    SubscriptionCanceled = 3,
    ProductNotReceived = 4,
    ProductUnacceptable = 5,
    Other = 6,
    ProcessingError = 7,
    AuthorizationError = 8,
    General = 9
}

// ============================================================================
// LEDGER ENUMS
// ============================================================================
public enum AccountType
{
    Asset = 0,
    Liability = 1,
    Equity = 2,
    Revenue = 3,
    Expense = 4
}

public enum LedgerEntryType
{
    Debit = 0,
    Credit = 1
}

// ============================================================================
// SECURITY ENUMS
// ============================================================================
public enum SecurityEventType
{
    Login = 0,
    Logout = 1,
    LoginFailed = 2,
    PasswordChanged = 3,
    AccountLocked = 4,
    AccountUnlocked = 5,
    PermissionChanged = 6,
    SuspiciousActivity = 7,
    DataBreach = 8,
    UnauthorizedAccess = 9
}

public enum AuditEventType
{
    Created = 0,
    Updated = 1,
    Deleted = 2,
    Accessed = 3,
    Exported = 4,
    Imported = 5,
    ConfigChanged = 6,
    StatusChanged = 7,
    PermissionGranted = 8,
    PermissionRevoked = 9
}

// ============================================================================
// RISK ENUMS
// ============================================================================
public enum RiskLevel
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

public enum FraudCheckResult
{
    Pass = 0,
    Fail = 1,
    Review = 2,
    Skip = 3,
    Error = 4
}
