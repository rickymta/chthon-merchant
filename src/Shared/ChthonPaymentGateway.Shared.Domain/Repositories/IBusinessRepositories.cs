using System.Linq.Expressions;
using ChthonPaymentGateway.Shared.Domain.Repositories;

namespace ChthonPaymentGateway.Shared.Domain.Repositories;

/// <summary>
/// Specific repository interfaces with business methods
/// These interfaces will be implemented by concrete repositories for each aggregate
/// </summary>

/// <summary>
/// Order repository interface with order-specific operations
/// </summary>
/// <typeparam name="TOrder">Order aggregate type</typeparam>
public interface IOrderRepository<TOrder> : IRepository<TOrder, Guid>
    where TOrder : class, IAggregateRoot<Guid>
{
    // Order-specific query methods
    Task<IEnumerable<TOrder>> GetOrdersByMerchantIdAsync(Guid merchantId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TOrder>> GetOrdersByStatusAsync(int status, CancellationToken cancellationToken = default);
    Task<IEnumerable<TOrder>> GetOrdersByDateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    Task<TOrder?> GetOrderByExternalIdAsync(string externalOrderId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TOrder>> GetPendingOrdersAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<TOrder>> GetExpiredOrdersAsync(DateTime expiryThreshold, CancellationToken cancellationToken = default);
    
    // Analytics methods
    Task<decimal> GetTotalOrderValueByMerchantAsync(Guid merchantId, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default);
    Task<int> GetOrderCountByStatusAsync(int status, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default);
    Task<decimal> GetAverageOrderValueAsync(Guid? merchantId = null, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Payment repository interface with payment-specific operations
/// </summary>
/// <typeparam name="TPayment">Payment aggregate type</typeparam>
public interface IPaymentRepository<TPayment> : IRepository<TPayment, Guid>
    where TPayment : class, IAggregateRoot<Guid>
{
    // Payment-specific query methods
    Task<IEnumerable<TPayment>> GetPaymentsByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TPayment>> GetPaymentsByMerchantIdAsync(Guid merchantId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TPayment>> GetPaymentsByStatusAsync(int status, CancellationToken cancellationToken = default);
    Task<IEnumerable<TPayment>> GetPaymentsByMethodAsync(int method, CancellationToken cancellationToken = default);
    Task<TPayment?> GetPaymentByTransactionIdAsync(string transactionId, CancellationToken cancellationToken = default);
    Task<TPayment?> GetPaymentByGatewayTransactionIdAsync(string gatewayTransactionId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TPayment>> GetFailedPaymentsAsync(DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default);
    Task<IEnumerable<TPayment>> GetPendingPaymentsAsync(CancellationToken cancellationToken = default);
    
    // Payment analytics methods
    Task<decimal> GetTotalPaymentVolumeAsync(DateTime? startDate = null, DateTime? endDate = null, Guid? merchantId = null, CancellationToken cancellationToken = default);
    Task<decimal> GetSuccessfulPaymentRateAsync(DateTime? startDate = null, DateTime? endDate = null, Guid? merchantId = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Merchant repository interface with merchant-specific operations
/// </summary>
/// <typeparam name="TMerchant">Merchant aggregate type</typeparam>
public interface IMerchantRepository<TMerchant> : IRepository<TMerchant, Guid>
    where TMerchant : class, IAggregateRoot<Guid>
{
    // Merchant-specific query methods
    Task<TMerchant?> GetMerchantByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<TMerchant?> GetMerchantByApiKeyAsync(string apiKey, CancellationToken cancellationToken = default);
    Task<IEnumerable<TMerchant>> GetMerchantsByStatusAsync(int status, CancellationToken cancellationToken = default);
    Task<IEnumerable<TMerchant>> GetActiveMerchantsAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<TMerchant>> GetMerchantsRequiringKycAsync(CancellationToken cancellationToken = default);
    
    // Merchant analytics methods
    Task<int> GetTotalMerchantCountAsync(CancellationToken cancellationToken = default);
    Task<int> GetActiveMerchantCountAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Wallet repository interface with wallet-specific operations
/// </summary>
/// <typeparam name="TWallet">Wallet aggregate type</typeparam>
public interface IWalletRepository<TWallet> : IRepository<TWallet, Guid>
    where TWallet : class, IAggregateRoot<Guid>
{
    // Wallet-specific query methods
    Task<IEnumerable<TWallet>> GetWalletsByMerchantIdAsync(Guid merchantId, CancellationToken cancellationToken = default);
    Task<TWallet?> GetWalletByMerchantAndCurrencyAsync(Guid merchantId, string currency, CancellationToken cancellationToken = default);
    Task<IEnumerable<TWallet>> GetWalletsByCurrencyAsync(string currency, CancellationToken cancellationToken = default);
    Task<IEnumerable<TWallet>> GetWalletsWithLowBalanceAsync(decimal threshold, CancellationToken cancellationToken = default);
    Task<IEnumerable<TWallet>> GetFrozenWalletsAsync(CancellationToken cancellationToken = default);
    
    // Wallet balance operations
    Task<decimal> GetTotalBalanceAsync(string currency, CancellationToken cancellationToken = default);
}

/// <summary>
/// Settlement repository interface with settlement-specific operations
/// </summary>
/// <typeparam name="TSettlement">Settlement aggregate type</typeparam>
public interface ISettlementRepository<TSettlement> : IRepository<TSettlement, Guid>
    where TSettlement : class, IAggregateRoot<Guid>
{
    // Settlement-specific query methods
    Task<IEnumerable<TSettlement>> GetSettlementsByMerchantIdAsync(Guid merchantId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TSettlement>> GetSettlementsByStatusAsync(int status, CancellationToken cancellationToken = default);
    Task<IEnumerable<TSettlement>> GetSettlementsByDateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    Task<IEnumerable<TSettlement>> GetPendingSettlementsAsync(CancellationToken cancellationToken = default);
    Task<TSettlement?> GetSettlementByBatchIdAsync(string batchId, CancellationToken cancellationToken = default);
    
    // Settlement analytics methods
    Task<decimal> GetTotalSettlementAmountAsync(DateTime? startDate = null, DateTime? endDate = null, Guid? merchantId = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Dispute repository interface with dispute-specific operations
/// </summary>
/// <typeparam name="TDispute">Dispute aggregate type</typeparam>
public interface IDisputeRepository<TDispute> : IRepository<TDispute, Guid>
    where TDispute : class, IAggregateRoot<Guid>
{
    // Dispute-specific query methods
    Task<IEnumerable<TDispute>> GetDisputesByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TDispute>> GetDisputesByMerchantIdAsync(Guid merchantId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TDispute>> GetDisputesByStatusAsync(int status, CancellationToken cancellationToken = default);
    Task<IEnumerable<TDispute>> GetOpenDisputesAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<TDispute>> GetDisputesRequiringResponseAsync(DateTime responseDeadline, CancellationToken cancellationToken = default);
    
    // Dispute analytics methods
    Task<decimal> GetDisputeRateAsync(DateTime? startDate = null, DateTime? endDate = null, Guid? merchantId = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Ledger repository interface with ledger-specific operations
/// </summary>
/// <typeparam name="TLedger">Ledger aggregate type</typeparam>
public interface ILedgerRepository<TLedger> : IRepository<TLedger, Guid>
    where TLedger : class, IAggregateRoot<Guid>
{
    // Ledger-specific query methods
    Task<IEnumerable<TLedger>> GetLedgerEntriesByAccountAsync(string accountId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TLedger>> GetLedgerEntriesByDateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    Task<IEnumerable<TLedger>> GetLedgerEntriesByTransactionIdAsync(Guid transactionId, CancellationToken cancellationToken = default);
    
    // Balance calculations
    Task<decimal> GetAccountBalanceAsync(string accountId, CancellationToken cancellationToken = default);
    Task<decimal> GetAccountBalanceAtDateAsync(string accountId, DateTime asOfDate, CancellationToken cancellationToken = default);
}

/// <summary>
/// Notification repository interface with notification-specific operations
/// </summary>
/// <typeparam name="TNotification">Notification aggregate type</typeparam>
public interface INotificationRepository<TNotification> : IRepository<TNotification, Guid>
    where TNotification : class, IAggregateRoot<Guid>
{
    // Notification-specific query methods
    Task<IEnumerable<TNotification>> GetNotificationsByRecipientAsync(string recipientId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TNotification>> GetUnreadNotificationsAsync(string recipientId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TNotification>> GetNotificationsByTypeAsync(int notificationType, CancellationToken cancellationToken = default);
    Task<IEnumerable<TNotification>> GetPendingNotificationsAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<TNotification>> GetFailedNotificationsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Analytics repository interface with analytics-specific operations
/// </summary>
/// <typeparam name="TAnalytics">Analytics aggregate type</typeparam>
public interface IAnalyticsRepository<TAnalytics> : IRepository<TAnalytics, Guid>
    where TAnalytics : class, IAggregateRoot<Guid>
{
    // Analytics-specific query methods
    Task<IEnumerable<TAnalytics>> GetAnalyticsDataByDateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    Task<IEnumerable<TAnalytics>> GetAnalyticsDataByMerchantAsync(Guid merchantId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TAnalytics>> GetAnalyticsDataByMetricTypeAsync(string metricType, CancellationToken cancellationToken = default);
    Task<TAnalytics?> GetLatestAnalyticsDataAsync(string metricType, Guid? merchantId = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Audit repository interface with audit-specific operations
/// </summary>
/// <typeparam name="TAudit">Audit aggregate type</typeparam>
public interface IAuditRepository<TAudit> : IRepository<TAudit, Guid>
    where TAudit : class, IAggregateRoot<Guid>
{
    // Audit-specific query methods
    Task<IEnumerable<TAudit>> GetAuditLogsByEntityAsync(string entityType, Guid entityId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TAudit>> GetAuditLogsByUserAsync(string userId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TAudit>> GetAuditLogsByActionAsync(string action, CancellationToken cancellationToken = default);
    Task<IEnumerable<TAudit>> GetAuditLogsByDateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
}

/// <summary>
/// Risk assessment repository interface with risk-specific operations
/// </summary>
/// <typeparam name="TRisk">Risk aggregate type</typeparam>
public interface IRiskRepository<TRisk> : IRepository<TRisk, Guid>
    where TRisk : class, IAggregateRoot<Guid>
{
    // Risk-specific query methods
    Task<IEnumerable<TRisk>> GetRiskAssessmentsByEntityAsync(string entityType, Guid entityId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TRisk>> GetHighRiskEntitiesAsync(decimal riskThreshold, CancellationToken cancellationToken = default);
    Task<IEnumerable<TRisk>> GetRiskAssessmentsByDateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    Task<TRisk?> GetLatestRiskAssessmentAsync(string entityType, Guid entityId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Compliance repository interface with compliance-specific operations
/// </summary>
/// <typeparam name="TCompliance">Compliance aggregate type</typeparam>
public interface IComplianceRepository<TCompliance> : IRepository<TCompliance, Guid>
    where TCompliance : class, IAggregateRoot<Guid>
{
    // Compliance-specific query methods
    Task<IEnumerable<TCompliance>> GetComplianceRecordsByEntityAsync(string entityType, Guid entityId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TCompliance>> GetComplianceRecordsByStatusAsync(int status, CancellationToken cancellationToken = default);
    Task<IEnumerable<TCompliance>> GetPendingComplianceChecksAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<TCompliance>> GetFailedComplianceChecksAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Reporting repository interface with reporting-specific operations
/// </summary>
/// <typeparam name="TReport">Report aggregate type</typeparam>
public interface IReportingRepository<TReport> : IRepository<TReport, Guid>
    where TReport : class, IAggregateRoot<Guid>
{
    // Reporting-specific query methods
    Task<IEnumerable<TReport>> GetReportsByTypeAsync(string reportType, CancellationToken cancellationToken = default);
    Task<IEnumerable<TReport>> GetReportsByDateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    Task<IEnumerable<TReport>> GetReportsByStatusAsync(int status, CancellationToken cancellationToken = default);
    Task<TReport?> GetLatestReportAsync(string reportType, CancellationToken cancellationToken = default);
    Task<IEnumerable<TReport>> GetScheduledReportsAsync(CancellationToken cancellationToken = default);
}
