using MongoDB.Bson.Serialization.Attributes;
using ChthonPaymentGateway.Infrastructure.Data.DatabaseContext;

namespace ChthonPaymentGateway.Infrastructure.Data.ReadModels;

/// <summary>
/// Transaction Read Model for aggregated reporting
/// </summary>
public class TransactionReadModel : BaseReadModel
{
    [BsonElement("transaction_id")]
    public string TransactionId { get; set; } = string.Empty;

    [BsonElement("merchant_id")]
    public string MerchantId { get; set; } = string.Empty;

    [BsonElement("transaction_type")]
    public string TransactionType { get; set; } = string.Empty; // auth, capture, refund, void

    [BsonElement("amount")]
    public decimal Amount { get; set; }

    [BsonElement("currency")]
    public string Currency { get; set; } = string.Empty;

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("processed_at")]
    public DateTime ProcessedAt { get; set; }
}

/// <summary>
/// Wallet Read Model for wallet operations
/// </summary>
public class WalletReadModel : BaseReadModel
{
    [BsonElement("wallet_id")]
    public string WalletId { get; set; } = string.Empty;

    [BsonElement("user_id")]
    public string UserId { get; set; } = string.Empty;

    [BsonElement("balance")]
    public decimal Balance { get; set; }

    [BsonElement("currency")]
    public string Currency { get; set; } = string.Empty;

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("limits")]
    public WalletLimitsInfo Limits { get; set; } = new();

    [BsonElement("recent_transactions")]
    public List<WalletTransactionInfo> RecentTransactions { get; set; } = new();
}

public class WalletLimitsInfo
{
    [BsonElement("daily_limit")]
    public decimal DailyLimit { get; set; }

    [BsonElement("monthly_limit")]
    public decimal MonthlyLimit { get; set; }

    [BsonElement("daily_spent")]
    public decimal DailySpent { get; set; }

    [BsonElement("monthly_spent")]
    public decimal MonthlySpent { get; set; }
}

public class WalletTransactionInfo
{
    [BsonElement("transaction_id")]
    public string TransactionId { get; set; } = string.Empty;

    [BsonElement("type")]
    public string Type { get; set; } = string.Empty; // top_up, withdrawal, payment

    [BsonElement("amount")]
    public decimal Amount { get; set; }

    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Settlement Read Model for settlement reporting
/// </summary>
public class SettlementReadModel : BaseReadModel
{
    [BsonElement("batch_id")]
    public string BatchId { get; set; } = string.Empty;

    [BsonElement("merchant_id")]
    public string MerchantId { get; set; } = string.Empty;

    [BsonElement("settlement_date")]
    public DateTime SettlementDate { get; set; }

    [BsonElement("total_amount")]
    public decimal TotalAmount { get; set; }

    [BsonElement("currency")]
    public string Currency { get; set; } = string.Empty;

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("transactions")]
    public List<SettlementTransactionInfo> Transactions { get; set; } = new();
}

public class SettlementTransactionInfo
{
    [BsonElement("payment_id")]
    public string PaymentId { get; set; } = string.Empty;

    [BsonElement("amount")]
    public decimal Amount { get; set; }

    [BsonElement("fee")]
    public decimal Fee { get; set; }

    [BsonElement("net_amount")]
    public decimal NetAmount { get; set; }
}

/// <summary>
/// Dispute Read Model for chargeback management
/// </summary>
public class DisputeReadModel : BaseReadModel
{
    [BsonElement("dispute_id")]
    public string DisputeId { get; set; } = string.Empty;

    [BsonElement("payment_id")]
    public string PaymentId { get; set; } = string.Empty;

    [BsonElement("merchant_id")]
    public string MerchantId { get; set; } = string.Empty;

    [BsonElement("amount")]
    public decimal Amount { get; set; }

    [BsonElement("currency")]
    public string Currency { get; set; } = string.Empty;

    [BsonElement("reason_code")]
    public string ReasonCode { get; set; } = string.Empty;

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("received_at")]
    public DateTime ReceivedAt { get; set; }

    [BsonElement("respond_by")]
    public DateTime RespondBy { get; set; }

    [BsonElement("evidence_submitted")]
    public bool EvidenceSubmitted { get; set; }
}

/// <summary>
/// Report Read Model for dashboard reports
/// </summary>
public class ReportReadModel : BaseReadModel
{
    [BsonElement("report_id")]
    public string ReportId { get; set; } = string.Empty;

    [BsonElement("merchant_id")]
    public string? MerchantId { get; set; }

    [BsonElement("report_type")]
    public string ReportType { get; set; } = string.Empty;

    [BsonElement("data")]
    public Dictionary<string, object> Data { get; set; } = new();

    [BsonElement("generated_at")]
    public DateTime GeneratedAt { get; set; }
}

/// <summary>
/// Audit Read Model for compliance and auditing
/// </summary>
public class AuditReadModel : BaseReadModel
{
    [BsonElement("entity_type")]
    public string EntityType { get; set; } = string.Empty;

    [BsonElement("entity_id")]
    public string EntityId { get; set; } = string.Empty;

    [BsonElement("action")]
    public string Action { get; set; } = string.Empty;

    [BsonElement("user_id")]
    public string? UserId { get; set; }

    [BsonElement("timestamp")]
    public DateTime Timestamp { get; set; }

    [BsonElement("changes")]
    public Dictionary<string, object> Changes { get; set; } = new();

    [BsonElement("metadata")]
    public Dictionary<string, string> Metadata { get; set; } = new();
}

/// <summary>
/// Daily Transaction Summary for analytics
/// </summary>
public class DailyTransactionSummary : BaseReadModel
{
    [BsonElement("date")]
    public DateTime Date { get; set; }

    [BsonElement("merchant_id")]
    public string? MerchantId { get; set; }

    [BsonElement("total_transactions")]
    public long TotalTransactions { get; set; }

    [BsonElement("total_volume")]
    public decimal TotalVolume { get; set; }

    [BsonElement("success_count")]
    public long SuccessCount { get; set; }

    [BsonElement("failed_count")]
    public long FailedCount { get; set; }

    [BsonElement("refund_count")]
    public long RefundCount { get; set; }

    [BsonElement("refund_amount")]
    public decimal RefundAmount { get; set; }
}

/// <summary>
/// Merchant Performance Metrics for dashboards
/// </summary>
public class MerchantPerformanceMetrics : BaseReadModel
{
    [BsonElement("merchant_id")]
    public string MerchantId { get; set; } = string.Empty;

    [BsonElement("period")]
    public string Period { get; set; } = string.Empty; // daily, weekly, monthly

    [BsonElement("start_date")]
    public DateTime StartDate { get; set; }

    [BsonElement("end_date")]
    public DateTime EndDate { get; set; }

    [BsonElement("metrics")]
    public Dictionary<string, decimal> Metrics { get; set; } = new();
}

/// <summary>
/// Payment Method Analytics
/// </summary>
public class PaymentMethodAnalytics : BaseReadModel
{
    [BsonElement("payment_method")]
    public string PaymentMethod { get; set; } = string.Empty;

    [BsonElement("date")]
    public DateTime Date { get; set; }

    [BsonElement("transaction_count")]
    public long TransactionCount { get; set; }

    [BsonElement("volume")]
    public decimal Volume { get; set; }

    [BsonElement("success_rate")]
    public decimal SuccessRate { get; set; }

    [BsonElement("avg_amount")]
    public decimal AverageAmount { get; set; }
}

/// <summary>
/// Real-time Dashboard Data
/// </summary>
public class RealTimeDashboard : BaseReadModel
{
    [BsonElement("merchant_id")]
    public string? MerchantId { get; set; }

    [BsonElement("dashboard_type")]
    public string DashboardType { get; set; } = string.Empty;

    [BsonElement("metrics")]
    public Dictionary<string, object> Metrics { get; set; } = new();

    [BsonElement("last_updated")]
    public DateTime LastUpdated { get; set; }
}
