using MongoDB.Driver;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using ChthonPaymentGateway.Infrastructure.Data.ReadModels;
using Microsoft.Extensions.Options;

namespace ChthonPaymentGateway.Infrastructure.Data.DatabaseContext;

/// <summary>
/// Read Database Context for CQRS Query operations
/// Uses MongoDB for optimized read operations and denormalized data
/// </summary>
public class ReadDbContext
{
    private readonly IMongoDatabase _database;

    public ReadDbContext(IOptions<MongoDbSettings> settings)
    {
        var client = new MongoClient(settings.Value.ConnectionString);
        _database = client.GetDatabase(settings.Value.DatabaseName);
    }

    // Read Models for optimized queries
    public IMongoCollection<MerchantReadModel> Merchants =>
        _database.GetCollection<MerchantReadModel>("merchants");

    public IMongoCollection<OrderReadModel> Orders =>
        _database.GetCollection<OrderReadModel>("orders");

    public IMongoCollection<PaymentReadModel> Payments =>
        _database.GetCollection<PaymentReadModel>("payments");

    public IMongoCollection<TransactionReadModel> Transactions =>
        _database.GetCollection<TransactionReadModel>("transactions");

    public IMongoCollection<WalletReadModel> Wallets =>
        _database.GetCollection<WalletReadModel>("wallets");

    public IMongoCollection<SettlementReadModel> Settlements =>
        _database.GetCollection<SettlementReadModel>("settlements");

    public IMongoCollection<DisputeReadModel> Disputes =>
        _database.GetCollection<DisputeReadModel>("disputes");

    public IMongoCollection<ReportReadModel> Reports =>
        _database.GetCollection<ReportReadModel>("reports");

    public IMongoCollection<AuditReadModel> AuditLogs =>
        _database.GetCollection<AuditReadModel>("audit_logs");

    // Analytics collections for reporting
    public IMongoCollection<DailyTransactionSummary> DailyTransactionSummaries =>
        _database.GetCollection<DailyTransactionSummary>("daily_transaction_summaries");

    public IMongoCollection<MerchantPerformanceMetrics> MerchantPerformanceMetrics =>
        _database.GetCollection<MerchantPerformanceMetrics>("merchant_performance_metrics");

    public IMongoCollection<PaymentMethodAnalytics> PaymentMethodAnalytics =>
        _database.GetCollection<PaymentMethodAnalytics>("payment_method_analytics");

    // Real-time dashboard data
    public IMongoCollection<RealTimeDashboard> RealTimeDashboards =>
        _database.GetCollection<RealTimeDashboard>("realtime_dashboards");

    public async Task InitializeAsync()
    {
        // Create indexes for optimal query performance
        await CreateIndexesAsync();
    }

    private async Task CreateIndexesAsync()
    {
        // Merchant indexes
        var merchantIndexes = Builders<MerchantReadModel>.IndexKeys;
        await Merchants.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<MerchantReadModel>(merchantIndexes.Ascending(x => x.MerchantId)),
            new CreateIndexModel<MerchantReadModel>(merchantIndexes.Ascending(x => x.Status)),
            new CreateIndexModel<MerchantReadModel>(merchantIndexes.Ascending(x => x.Email)),
            new CreateIndexModel<MerchantReadModel>(merchantIndexes.Text(x => x.BusinessName))
        });

        // Order indexes
        var orderIndexes = Builders<OrderReadModel>.IndexKeys;
        await Orders.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<OrderReadModel>(orderIndexes.Ascending(x => x.OrderId)),
            new CreateIndexModel<OrderReadModel>(orderIndexes.Ascending(x => x.MerchantId)),
            new CreateIndexModel<OrderReadModel>(orderIndexes.Descending(x => x.CreatedAt)),
            new CreateIndexModel<OrderReadModel>(orderIndexes.Ascending(x => x.Status)),
            new CreateIndexModel<OrderReadModel>(orderIndexes.Ascending(x => x.PaymentSessionId))
        });

        // Payment indexes
        var paymentIndexes = Builders<PaymentReadModel>.IndexKeys;
        await Payments.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<PaymentReadModel>(paymentIndexes.Ascending(x => x.PaymentId)),
            new CreateIndexModel<PaymentReadModel>(paymentIndexes.Ascending(x => x.OrderId)),
            new CreateIndexModel<PaymentReadModel>(paymentIndexes.Ascending(x => x.MerchantId)),
            new CreateIndexModel<PaymentReadModel>(paymentIndexes.Descending(x => x.CreatedAt)),
            new CreateIndexModel<PaymentReadModel>(paymentIndexes.Ascending(x => x.Status)),
            new CreateIndexModel<PaymentReadModel>(paymentIndexes.Ascending(x => x.PaymentMethod)),
            new CreateIndexModel<PaymentReadModel>(paymentIndexes.Ascending(x => x.AcquirerReference))
        });

        // Transaction indexes for reporting
        var transactionIndexes = Builders<TransactionReadModel>.IndexKeys;
        await Transactions.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<TransactionReadModel>(transactionIndexes.Ascending(x => x.TransactionId)),
            new CreateIndexModel<TransactionReadModel>(transactionIndexes.Ascending(x => x.MerchantId)),
            new CreateIndexModel<TransactionReadModel>(transactionIndexes.Descending(x => x.ProcessedAt)),
            new CreateIndexModel<TransactionReadModel>(transactionIndexes.Ascending(x => x.TransactionType)),
            new CreateIndexModel<TransactionReadModel>(transactionIndexes.Ascending(x => x.Status)),
            new CreateIndexModel<TransactionReadModel>(
                transactionIndexes.Ascending(x => x.MerchantId).Descending(x => x.ProcessedAt))
        });

        // Wallet indexes
        var walletIndexes = Builders<WalletReadModel>.IndexKeys;
        await Wallets.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<WalletReadModel>(walletIndexes.Ascending(x => x.WalletId)),
            new CreateIndexModel<WalletReadModel>(walletIndexes.Ascending(x => x.UserId)),
            new CreateIndexModel<WalletReadModel>(walletIndexes.Ascending(x => x.Status))
        });

        // Audit indexes
        var auditIndexes = Builders<AuditReadModel>.IndexKeys;
        await AuditLogs.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<AuditReadModel>(auditIndexes.Descending(x => x.Timestamp)),
            new CreateIndexModel<AuditReadModel>(auditIndexes.Ascending(x => x.UserId)),
            new CreateIndexModel<AuditReadModel>(auditIndexes.Ascending(x => x.EntityType)),
            new CreateIndexModel<AuditReadModel>(auditIndexes.Ascending(x => x.Action)),
            new CreateIndexModel<AuditReadModel>(
                auditIndexes.Ascending(x => x.EntityType).Descending(x => x.Timestamp))
        });

        // Analytics indexes
        var dailySummaryIndexes = Builders<DailyTransactionSummary>.IndexKeys;
        await DailyTransactionSummaries.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<DailyTransactionSummary>(dailySummaryIndexes.Descending(x => x.Date)),
            new CreateIndexModel<DailyTransactionSummary>(dailySummaryIndexes.Ascending(x => x.MerchantId)),
            new CreateIndexModel<DailyTransactionSummary>(
                dailySummaryIndexes.Ascending(x => x.MerchantId).Descending(x => x.Date))
        });
    }
}

/// <summary>
/// MongoDB configuration settings
/// </summary>
public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
    public int MaxConnectionPoolSize { get; set; } = 100;
    public TimeSpan MaxConnectionIdleTime { get; set; } = TimeSpan.FromMinutes(30);
    public TimeSpan MaxConnectionLifeTime { get; set; } = TimeSpan.FromMinutes(30);
}

/// <summary>
/// Base class for all read models in MongoDB
/// </summary>
public abstract class BaseReadModel
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("version")]
    public long Version { get; set; } = 1;
}
