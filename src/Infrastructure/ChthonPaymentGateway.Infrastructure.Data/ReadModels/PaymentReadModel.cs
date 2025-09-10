using MongoDB.Bson.Serialization.Attributes;
using ChthonPaymentGateway.Infrastructure.Data.DatabaseContext;

namespace ChthonPaymentGateway.Infrastructure.Data.ReadModels;

/// <summary>
/// Payment Read Model for MongoDB queries
/// Optimized for payment tracking and reporting
/// </summary>
public class PaymentReadModel : BaseReadModel
{
    [BsonElement("payment_id")]
    public string PaymentId { get; set; } = string.Empty;

    [BsonElement("order_id")]
    public string OrderId { get; set; } = string.Empty;

    [BsonElement("merchant_id")]
    public string MerchantId { get; set; } = string.Empty;

    [BsonElement("amount")]
    public decimal Amount { get; set; }

    [BsonElement("currency")]
    public string Currency { get; set; } = string.Empty;

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("payment_method")]
    public string PaymentMethod { get; set; } = string.Empty;

    [BsonElement("card_info")]
    public CardInfo? CardInfo { get; set; }

    [BsonElement("digital_wallet_info")]
    public DigitalWalletInfo? DigitalWalletInfo { get; set; }

    [BsonElement("bank_transfer_info")]
    public BankTransferInfo? BankTransferInfo { get; set; }

    [BsonElement("acquirer")]
    public string? Acquirer { get; set; }

    [BsonElement("acquirer_reference")]
    public string? AcquirerReference { get; set; }

    [BsonElement("authorization_code")]
    public string? AuthorizationCode { get; set; }

    [BsonElement("three_ds_info")]
    public ThreeDSInfo? ThreeDSInfo { get; set; }

    [BsonElement("fees")]
    public FeeBreakdown Fees { get; set; } = new();

    [BsonElement("settlement_info")]
    public PaymentSettlementInfo? SettlementInfo { get; set; }

    [BsonElement("refunds")]
    public List<RefundInfo> Refunds { get; set; } = new();

    [BsonElement("disputes")]
    public List<DisputeInfo> Disputes { get; set; } = new();

    [BsonElement("risk_assessment")]
    public RiskAssessment RiskAssessment { get; set; } = new();

    [BsonElement("processing_logs")]
    public List<ProcessingLog> ProcessingLogs { get; set; } = new();

    [BsonElement("authorized_at")]
    public DateTime? AuthorizedAt { get; set; }

    [BsonElement("captured_at")]
    public DateTime? CapturedAt { get; set; }

    [BsonElement("failed_at")]
    public DateTime? FailedAt { get; set; }

    [BsonElement("failure_reason")]
    public string? FailureReason { get; set; }

    [BsonElement("failure_code")]
    public string? FailureCode { get; set; }

    [BsonElement("metadata")]
    public Dictionary<string, string> Metadata { get; set; } = new();
}

public class CardInfo
{
    [BsonElement("masked_pan")]
    public string MaskedPAN { get; set; } = string.Empty;

    [BsonElement("brand")]
    public string Brand { get; set; } = string.Empty;

    [BsonElement("type")]
    public string Type { get; set; } = string.Empty; // debit, credit, prepaid

    [BsonElement("issuer_country")]
    public string? IssuerCountry { get; set; }

    [BsonElement("issuer_bank")]
    public string? IssuerBank { get; set; }

    [BsonElement("expiry_month")]
    public int ExpiryMonth { get; set; }

    [BsonElement("expiry_year")]
    public int ExpiryYear { get; set; }

    [BsonElement("cardholder_name")]
    public string? CardholderName { get; set; }

    [BsonElement("token")]
    public string? Token { get; set; }

    [BsonElement("fingerprint")]
    public string? Fingerprint { get; set; }
}

public class DigitalWalletInfo
{
    [BsonElement("provider")]
    public string Provider { get; set; } = string.Empty; // apple_pay, google_pay, samsung_pay

    [BsonElement("wallet_id")]
    public string? WalletId { get; set; }

    [BsonElement("device_id")]
    public string? DeviceId { get; set; }

    [BsonElement("underlying_card")]
    public CardInfo? UnderlyingCard { get; set; }
}

public class BankTransferInfo
{
    [BsonElement("bank_code")]
    public string BankCode { get; set; } = string.Empty;

    [BsonElement("bank_name")]
    public string BankName { get; set; } = string.Empty;

    [BsonElement("account_holder")]
    public string AccountHolder { get; set; } = string.Empty;

    [BsonElement("reference_number")]
    public string? ReferenceNumber { get; set; }
}

public class ThreeDSInfo
{
    [BsonElement("version")]
    public string Version { get; set; } = string.Empty;

    [BsonElement("authentication_status")]
    public string AuthenticationStatus { get; set; } = string.Empty;

    [BsonElement("eci")]
    public string? ECI { get; set; }

    [BsonElement("cavv")]
    public string? CAVV { get; set; }

    [BsonElement("xid")]
    public string? XID { get; set; }

    [BsonElement("ds_trans_id")]
    public string? DSTransID { get; set; }

    [BsonElement("challenge_performed")]
    public bool ChallengePerformed { get; set; }

    [BsonElement("challenge_method")]
    public string? ChallengeMethod { get; set; } // otp, app_based, etc.
}

public class FeeBreakdown
{
    [BsonElement("processing_fee")]
    public decimal ProcessingFee { get; set; }

    [BsonElement("acquirer_fee")]
    public decimal AcquirerFee { get; set; }

    [BsonElement("network_fee")]
    public decimal NetworkFee { get; set; }

    [BsonElement("gateway_fee")]
    public decimal GatewayFee { get; set; }

    [BsonElement("total_fee")]
    public decimal TotalFee { get; set; }

    [BsonElement("merchant_receives")]
    public decimal MerchantReceives { get; set; }

    [BsonElement("currency")]
    public string Currency { get; set; } = string.Empty;
}

public class PaymentSettlementInfo
{
    [BsonElement("batch_id")]
    public string? BatchId { get; set; }

    [BsonElement("settlement_date")]
    public DateTime? SettlementDate { get; set; }

    [BsonElement("settled_amount")]
    public decimal SettledAmount { get; set; }

    [BsonElement("settlement_currency")]
    public string SettlementCurrency { get; set; } = string.Empty;

    [BsonElement("exchange_rate")]
    public decimal? ExchangeRate { get; set; }

    [BsonElement("payout_id")]
    public string? PayoutId { get; set; }
}

public class RefundInfo
{
    [BsonElement("refund_id")]
    public string RefundId { get; set; } = string.Empty;

    [BsonElement("amount")]
    public decimal Amount { get; set; }

    [BsonElement("reason")]
    public string? Reason { get; set; }

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("processed_at")]
    public DateTime? ProcessedAt { get; set; }

    [BsonElement("acquirer_reference")]
    public string? AcquirerReference { get; set; }
}

public class DisputeInfo
{
    [BsonElement("dispute_id")]
    public string DisputeId { get; set; } = string.Empty;

    [BsonElement("reason_code")]
    public string ReasonCode { get; set; } = string.Empty;

    [BsonElement("amount")]
    public decimal Amount { get; set; }

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("received_at")]
    public DateTime ReceivedAt { get; set; }

    [BsonElement("respond_by")]
    public DateTime RespondBy { get; set; }

    [BsonElement("evidence_required")]
    public List<string> EvidenceRequired { get; set; } = new();
}

public class RiskAssessment
{
    [BsonElement("score")]
    public decimal Score { get; set; }

    [BsonElement("level")]
    public string Level { get; set; } = string.Empty; // low, medium, high

    [BsonElement("rules_triggered")]
    public List<string> RulesTriggered { get; set; } = new();

    [BsonElement("recommendation")]
    public string Recommendation { get; set; } = string.Empty; // approve, decline, review

    [BsonElement("factors")]
    public Dictionary<string, decimal> Factors { get; set; } = new();
}

public class ProcessingLog
{
    [BsonElement("timestamp")]
    public DateTime Timestamp { get; set; }

    [BsonElement("step")]
    public string Step { get; set; } = string.Empty;

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("message")]
    public string? Message { get; set; }

    [BsonElement("duration_ms")]
    public long DurationMs { get; set; }

    [BsonElement("metadata")]
    public Dictionary<string, string> Metadata { get; set; } = new();
}
