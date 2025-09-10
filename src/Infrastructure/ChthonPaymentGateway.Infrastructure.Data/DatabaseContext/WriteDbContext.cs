using Microsoft.EntityFrameworkCore;
using ChthonPaymentGateway.Shared.Domain.Aggregates;
using ChthonPaymentGateway.Shared.Domain.Entities;
using ChthonPaymentGateway.Shared.Domain.Services;

namespace ChthonPaymentGateway.Infrastructure.Data.DatabaseContext;

/// <summary>
/// Write Database Context for CQRS Command operations
/// Uses MySQL with Entity Framework for transactional data
/// </summary>
public class WriteDbContext : DbContext
{
    private readonly IUserContextProvider? _userContextProvider;

    public WriteDbContext(DbContextOptions<WriteDbContext> options) : base(options)
    {
    }

    public WriteDbContext(DbContextOptions<WriteDbContext> options, IUserContextProvider userContextProvider) 
        : base(options)
    {
        _userContextProvider = userContextProvider;
    }

    // Merchant Domain
    public DbSet<MerchantAggregate> Merchants { get; set; }
    public DbSet<MerchantContract> MerchantContracts { get; set; }
    public DbSet<PaymentMethodEntity> PaymentMethods { get; set; }
    public DbSet<MerchantConfiguration> MerchantConfigurations { get; set; }
    public DbSet<Webhook> Webhooks { get; set; }

    // Order Domain
    public DbSet<OrderAggregate> Orders { get; set; }
    public DbSet<PaymentSession> PaymentSessions { get; set; }
    public DbSet<IdempotencyKey> IdempotencyKeys { get; set; }

    // Payment Domain
    public DbSet<PaymentTransaction> PaymentTransactions { get; set; }
    public DbSet<PaymentAuthorization> PaymentAuthorizations { get; set; }
    public DbSet<PaymentCapture> PaymentCaptures { get; set; }
    public DbSet<PaymentRefund> PaymentRefunds { get; set; }
    public DbSet<CardToken> CardTokens { get; set; }

    // Ledger Domain
    public DbSet<LedgerEntry> LedgerEntries { get; set; }
    public DbSet<Account> Accounts { get; set; }
    public DbSet<FinancialTransaction> FinancialTransactions { get; set; }

    // Wallet Domain
    public DbSet<WalletAggregate> Wallets { get; set; }
    public DbSet<WalletTransaction> WalletTransactions { get; set; }
    public DbSet<WalletLimit> WalletLimits { get; set; }

    // Settlement Domain
    public DbSet<SettlementAggregate> Settlements { get; set; }
    public DbSet<SettlementEntry> SettlementEntries { get; set; }
    public DbSet<Payout> Payouts { get; set; }

    // Dispute Domain
    public DbSet<DisputeAggregate> Disputes { get; set; }
    public DbSet<ChargebackEvent> ChargebackEvents { get; set; }
    public DbSet<EvidenceKit> EvidenceKits { get; set; }

    // Audit Domain
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<SecurityEvent> SecurityEvents { get; set; }
    
    // Compliance and Risk Management
    public DbSet<ComplianceCheck> ComplianceChecks { get; set; }
    public DbSet<RiskAssessment> RiskAssessments { get; set; }
    public DbSet<RiskRule> RiskRules { get; set; }
    
    // Notification and Reporting
    public DbSet<NotificationTemplate> NotificationTemplates { get; set; }
    public DbSet<CustomMetric> CustomMetrics { get; set; }
    public DbSet<ReportDefinition> ReportDefinitions { get; set; }
    
    // Checkout Management
    public DbSet<CheckoutSession> CheckoutSessions { get; set; }

    // Outbox Pattern for reliable messaging
    public DbSet<OutboxEvent> OutboxEvents { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all configurations from assemblies
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WriteDbContext).Assembly);

        // Configure MySQL specific settings
        ConfigureMySqlSettings(modelBuilder);

        // Configure Outbox pattern
        ConfigureOutboxPattern(modelBuilder);

        // Configure audit fields
        ConfigureAuditFields(modelBuilder);
    }

    private static void ConfigureMySqlSettings(ModelBuilder modelBuilder)
    {
        // Configure string lengths for MySQL optimization
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(string))
                {
                    // Default string length for MySQL
                    property.SetMaxLength(500);
                }

                if (property.ClrType == typeof(decimal) || property.ClrType == typeof(decimal?))
                {
                    // Configure decimal precision for financial data
                    property.SetPrecision(18);
                    property.SetScale(4);
                }
            }
        }
    }

    private static void ConfigureOutboxPattern(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EventType).HasMaxLength(250).IsRequired();
            entity.Property(e => e.AggregateId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.EventData).HasMaxLength(4000).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.HasIndex(e => new { e.CreatedAt, e.Processed });
        });
    }

    private static void ConfigureAuditFields(ModelBuilder modelBuilder)
    {
        // Configure audit fields for all entities that implement IAuditableEntity
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IAuditableEntity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .Property<DateTime>("CreatedAt")
                    .HasDefaultValueSql("NOW()");

                modelBuilder.Entity(entityType.ClrType)
                    .Property<DateTime?>("UpdatedAt");

                modelBuilder.Entity(entityType.ClrType)
                    .Property<string>("CreatedBy")
                    .HasMaxLength(100);

                modelBuilder.Entity(entityType.ClrType)
                    .Property<string>("UpdatedBy")
                    .HasMaxLength(100);
            }
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Update audit fields
        UpdateAuditFields();

        // Save changes and publish domain events through outbox pattern
        var result = await base.SaveChangesAsync(cancellationToken);

        return result;
    }

    private void UpdateAuditFields()
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.Entity is IAuditableEntity && 
                       (e.State == EntityState.Added || e.State == EntityState.Modified));

        foreach (var entry in entries)
        {
            var entity = (IAuditableEntity)entry.Entity;
            var now = DateTime.UtcNow;

            if (entry.State == EntityState.Added)
            {
                entity.CreatedAt = now;
                entity.CreatedBy = GetCurrentUserId();
            }
            else
            {
                entity.UpdatedAt = now;
                entity.UpdatedBy = GetCurrentUserId();
            }
        }
    }

    private string GetCurrentUserId()
    {
        return _userContextProvider?.GetCurrentUserId() ?? "system";
    }
}

/// <summary>
/// Base interface for auditable entities
/// </summary>
public interface IAuditableEntity
{
    DateTime CreatedAt { get; set; }
    DateTime? UpdatedAt { get; set; }
    string? CreatedBy { get; set; }
    string? UpdatedBy { get; set; }
}

/// <summary>
/// Outbox event for reliable messaging pattern
/// </summary>
public class OutboxEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EventType { get; set; } = string.Empty;
    public string AggregateId { get; set; } = string.Empty;
    public string EventData { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool Processed { get; set; } = false;
    public DateTime? ProcessedAt { get; set; }
    public string? Error { get; set; }
    public int RetryCount { get; set; } = 0;
}
