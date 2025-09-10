using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using ChthonPaymentGateway.Infrastructure.Data.DatabaseContext;

namespace ChthonPaymentGateway.Infrastructure.Data.ReadModels;

/// <summary>
/// Merchant Read Model for MongoDB queries
/// Optimized for merchant lookup and dashboard operations
/// </summary>
public class MerchantReadModel : BaseReadModel
{
    [BsonElement("merchant_id")]
    public string MerchantId { get; set; } = string.Empty;

    [BsonElement("business_name")]
    public string BusinessName { get; set; } = string.Empty;

    [BsonElement("email")]
    public string Email { get; set; } = string.Empty;

    [BsonElement("phone")]
    public string Phone { get; set; } = string.Empty;

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("country")]
    public string Country { get; set; } = string.Empty;

    [BsonElement("currency")]
    public string Currency { get; set; } = string.Empty;

    [BsonElement("payment_methods")]
    public List<PaymentMethodInfo> PaymentMethods { get; set; } = new();

    [BsonElement("mid_mcc_config")]
    public MidMccConfiguration MidMccConfig { get; set; } = new();

    [BsonElement("settlement_info")]
    public SettlementInfo SettlementInfo { get; set; } = new();

    [BsonElement("webhook_endpoints")]
    public List<WebhookEndpoint> WebhookEndpoints { get; set; } = new();

    [BsonElement("metrics")]
    public MerchantMetrics Metrics { get; set; } = new();

    [BsonElement("onboarded_at")]
    public DateTime OnboardedAt { get; set; }

    [BsonElement("last_transaction_at")]
    public DateTime? LastTransactionAt { get; set; }

    [BsonElement("risk_score")]
    public decimal RiskScore { get; set; }

    [BsonElement("tags")]
    public List<string> Tags { get; set; } = new();
}

public class PaymentMethodInfo
{
    [BsonElement("type")]
    public string Type { get; set; } = string.Empty;

    [BsonElement("enabled")]
    public bool Enabled { get; set; }

    [BsonElement("fee_percentage")]
    public decimal FeePercentage { get; set; }

    [BsonElement("fee_fixed")]
    public decimal FeeFixed { get; set; }

    [BsonElement("currency")]
    public string Currency { get; set; } = string.Empty;
}

public class MidMccConfiguration
{
    [BsonElement("merchant_id")]
    public string MerchantId { get; set; } = string.Empty;

    [BsonElement("mcc")]
    public string MCC { get; set; } = string.Empty;

    [BsonElement("acquirer_configs")]
    public List<AcquirerConfig> AcquirerConfigs { get; set; } = new();
}

public class AcquirerConfig
{
    [BsonElement("acquirer_name")]
    public string AcquirerName { get; set; } = string.Empty;

    [BsonElement("merchant_id")]
    public string MerchantId { get; set; } = string.Empty;

    [BsonElement("terminal_id")]
    public string TerminalId { get; set; } = string.Empty;

    [BsonElement("enabled")]
    public bool Enabled { get; set; }
}

public class SettlementInfo
{
    [BsonElement("bank_account")]
    public BankAccountInfo BankAccount { get; set; } = new();

    [BsonElement("settlement_schedule")]
    public string SettlementSchedule { get; set; } = "T+2";

    [BsonElement("cutoff_time")]
    public string CutoffTime { get; set; } = "23:59";

    [BsonElement("minimum_settlement_amount")]
    public decimal MinimumSettlementAmount { get; set; }
}

public class BankAccountInfo
{
    [BsonElement("account_holder_name")]
    public string AccountHolderName { get; set; } = string.Empty;

    [BsonElement("account_number")]
    public string AccountNumber { get; set; } = string.Empty;

    [BsonElement("routing_number")]
    public string RoutingNumber { get; set; } = string.Empty;

    [BsonElement("bank_name")]
    public string BankName { get; set; } = string.Empty;

    [BsonElement("swift_code")]
    public string SwiftCode { get; set; } = string.Empty;
}

public class WebhookEndpoint
{
    [BsonElement("url")]
    public string Url { get; set; } = string.Empty;

    [BsonElement("events")]
    public List<string> Events { get; set; } = new();

    [BsonElement("secret")]
    public string Secret { get; set; } = string.Empty;

    [BsonElement("enabled")]
    public bool Enabled { get; set; }

    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; }
}

public class MerchantMetrics
{
    [BsonElement("total_transactions")]
    public long TotalTransactions { get; set; }

    [BsonElement("total_volume")]
    public decimal TotalVolume { get; set; }

    [BsonElement("success_rate")]
    public decimal SuccessRate { get; set; }

    [BsonElement("avg_transaction_amount")]
    public decimal AverageTransactionAmount { get; set; }

    [BsonElement("last_30_days")]
    public PeriodMetrics Last30Days { get; set; } = new();

    [BsonElement("last_7_days")]
    public PeriodMetrics Last7Days { get; set; } = new();

    [BsonElement("today")]
    public PeriodMetrics Today { get; set; } = new();
}

public class PeriodMetrics
{
    [BsonElement("transaction_count")]
    public long TransactionCount { get; set; }

    [BsonElement("volume")]
    public decimal Volume { get; set; }

    [BsonElement("success_rate")]
    public decimal SuccessRate { get; set; }

    [BsonElement("refund_count")]
    public long RefundCount { get; set; }

    [BsonElement("refund_amount")]
    public decimal RefundAmount { get; set; }

    [BsonElement("chargeback_count")]
    public long ChargebackCount { get; set; }

    [BsonElement("chargeback_amount")]
    public decimal ChargebackAmount { get; set; }
}
