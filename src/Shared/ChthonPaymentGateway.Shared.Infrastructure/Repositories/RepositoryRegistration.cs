using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using ChthonPaymentGateway.Shared.Domain.Repositories;
using ChthonPaymentGateway.Shared.Infrastructure.Persistence;
using ChthonPaymentGateway.Shared.Infrastructure.Repositories.EntityFramework;
using ChthonPaymentGateway.Shared.Infrastructure.Repositories.MongoDB;
using ChthonPaymentGateway.Order.Infrastructure.Repositories;

namespace ChthonPaymentGateway.Shared.Infrastructure.Repositories;

/// <summary>
/// Repository pattern registration for dependency injection
/// Configures both Entity Framework (write) and MongoDB (read) repositories
/// </summary>
public static class RepositoryRegistration
{
    /// <summary>
    /// Register all repository patterns and dependencies
    /// </summary>
    public static IServiceCollection AddRepositoryPattern(
        this IServiceCollection services, 
        string sqlConnectionString,
        string mongoConnectionString,
        string mongoDatabaseName)
    {
        // Register Entity Framework (Write Side)
        services.AddEntityFrameworkRepositories(sqlConnectionString);
        
        // Register MongoDB (Read Side)
        services.AddMongoDbRepositories(mongoConnectionString, mongoDatabaseName);
        
        // Register Unit of Work
        services.AddUnitOfWork();
        
        // Register domain-specific repositories
        services.AddDomainRepositories();

        return services;
    }

    /// <summary>
    /// Register Entity Framework repositories for write operations
    /// </summary>
    public static IServiceCollection AddEntityFrameworkRepositories(
        this IServiceCollection services,
        string connectionString)
    {
        // Register DbContext
        services.AddDbContext<WriteDbContext>(options =>
        {
            options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString), mySqlOptions =>
            {
                mySqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
                    
                mySqlOptions.MigrationsAssembly("ChthonPaymentGateway.Shared.Infrastructure");
            });
            
            // Enable sensitive data logging in development
            #if DEBUG
            options.EnableSensitiveDataLogging();
            options.EnableDetailedErrors();
            #endif
        });

        // Register generic repository
        services.AddScoped(typeof(IRepository<,>), typeof(BaseRepository<,>));
        services.AddScoped(typeof(IWriteRepository<,>), typeof(BaseRepository<,>));

        return services;
    }

    /// <summary>
    /// Register MongoDB repositories for read operations
    /// </summary>
    public static IServiceCollection AddMongoDbRepositories(
        this IServiceCollection services,
        string connectionString,
        string databaseName)
    {
        // Register MongoDB client
        services.AddSingleton<IMongoClient>(sp =>
        {
            var settings = MongoClientSettings.FromConnectionString(connectionString);
            
            // Configure connection settings
            settings.MaxConnectionPoolSize = 500;
            settings.MinConnectionPoolSize = 5;
            settings.MaxConnectionIdleTime = TimeSpan.FromMinutes(5);
            settings.ServerSelectionTimeout = TimeSpan.FromSeconds(10);
            settings.ConnectTimeout = TimeSpan.FromSeconds(10);
            settings.SocketTimeout = TimeSpan.FromSeconds(30);
            
            // Enable retries
            settings.RetryWrites = true;
            settings.RetryReads = true;
            
            return new MongoClient(settings);
        });

        // Register MongoDB database
        services.AddScoped<IMongoDatabase>(sp =>
        {
            var client = sp.GetRequiredService<IMongoClient>();
            return client.GetDatabase(databaseName);
        });

        // Register read context
        services.AddScoped<IReadDbContext, MongoReadDbContext>();

        // Register generic read repository
        services.AddScoped(typeof(IReadOnlyRepository<,>), typeof(MongoReadRepository<,>));

        return services;
    }

    /// <summary>
    /// Register Unit of Work pattern
    /// </summary>
    public static IServiceCollection AddUnitOfWork(this IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }

    /// <summary>
    /// Register domain-specific repositories
    /// </summary>
    public static IServiceCollection AddDomainRepositories(this IServiceCollection services)
    {
        // Order domain repositories
        services.AddScoped<IOrderRepository<OrderAggregate>, OrderRepository>();
        
        // Payment domain repositories
        services.AddScoped<IPaymentRepository<PaymentAggregate>, PaymentRepository>();
        
        // Merchant domain repositories
        services.AddScoped<IMerchantRepository<MerchantAggregate>, MerchantRepository>();

        // Add more domain-specific repositories as needed
        // services.AddScoped<IWalletRepository<WalletAggregate>, WalletRepository>();
        // services.AddScoped<ILedgerRepository<LedgerAggregate>, LedgerRepository>();
        // services.AddScoped<ISettlementRepository<SettlementAggregate>, SettlementRepository>();
        // services.AddScoped<IDisputeRepository<DisputeAggregate>, DisputeRepository>();
        // services.AddScoped<INotificationRepository<NotificationAggregate>, NotificationRepository>();
        // services.AddScoped<IAnalyticsRepository<AnalyticsAggregate>, AnalyticsRepository>();
        // services.AddScoped<IAuditRepository<AuditAggregate>, AuditRepository>();
        // services.AddScoped<IRiskRepository<RiskAggregate>, RiskRepository>();
        // services.AddScoped<IReportingRepository<ReportingAggregate>, ReportingRepository>();
        // services.AddScoped<IComplianceRepository<ComplianceAggregate>, ComplianceRepository>();

        return services;
    }

    /// <summary>
    /// Configure repository caching strategies
    /// </summary>
    public static IServiceCollection AddRepositoryCaching(
        this IServiceCollection services,
        Action<RepositoryCacheOptions>? configureOptions = null)
    {
        var options = new RepositoryCacheOptions();
        configureOptions?.Invoke(options);
        
        services.AddSingleton(options);

        // Register cache-aware repositories
        services.Decorate(typeof(IReadOnlyRepository<,>), typeof(CachedReadRepository<,>));

        return services;
    }

    /// <summary>
    /// Add repository health checks
    /// </summary>
    public static IServiceCollection AddRepositoryHealthChecks(
        this IServiceCollection services,
        string sqlConnectionString,
        string mongoConnectionString)
    {
        services.AddHealthChecks()
            .AddMySql(sqlConnectionString, name: "mysql-write-db")
            .AddMongoDb(mongoConnectionString, name: "mongodb-read-db");

        return services;
    }

    /// <summary>
    /// Configure repository performance monitoring
    /// </summary>
    public static IServiceCollection AddRepositoryMonitoring(this IServiceCollection services)
    {
        // Register performance interceptors
        services.Decorate(typeof(IRepository<,>), typeof(PerformanceMonitoringRepository<,>));
        services.Decorate(typeof(IReadOnlyRepository<,>), typeof(PerformanceMonitoringReadRepository<,>));

        return services;
    }
}

/// <summary>
/// Repository cache configuration options
/// </summary>
public class RepositoryCacheOptions
{
    public TimeSpan DefaultCacheDuration { get; set; } = TimeSpan.FromMinutes(5);
    public int MaxCacheSize { get; set; } = 1000;
    public bool EnableCaching { get; set; } = true;
    public string CacheKeyPrefix { get; set; } = "repo:";
    public Dictionary<Type, TimeSpan> EntitySpecificCacheDurations { get; set; } = new();
}

/// <summary>
/// Repository factory for dynamic repository creation
/// Useful for multi-tenant scenarios or when repository type is determined at runtime
/// </summary>
public interface IRepositoryFactory
{
    IRepository<TEntity, TKey> CreateRepository<TEntity, TKey>() 
        where TEntity : class, IAggregateRoot<TKey>
        where TKey : struct;
        
    IReadOnlyRepository<TEntity, TKey> CreateReadOnlyRepository<TEntity, TKey>()
        where TEntity : class, IAggregateRoot<TKey>
        where TKey : struct;
}

public class RepositoryFactory : IRepositoryFactory
{
    private readonly IServiceProvider _serviceProvider;

    public RepositoryFactory(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public IRepository<TEntity, TKey> CreateRepository<TEntity, TKey>() 
        where TEntity : class, IAggregateRoot<TKey>
        where TKey : struct
    {
        return _serviceProvider.GetRequiredService<IRepository<TEntity, TKey>>();
    }

    public IReadOnlyRepository<TEntity, TKey> CreateReadOnlyRepository<TEntity, TKey>()
        where TEntity : class, IAggregateRoot<TKey>
        where TKey : struct
    {
        return _serviceProvider.GetRequiredService<IReadOnlyRepository<TEntity, TKey>>();
    }
}

/// <summary>
/// Extension methods for configuring repositories in startup
/// </summary>
public static class RepositoryStartupExtensions
{
    /// <summary>
    /// Apply pending migrations and seed data
    /// </summary>
    public static async Task InitializeRepositoriesAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        
        // Apply EF Core migrations
        var dbContext = scope.ServiceProvider.GetRequiredService<WriteDbContext>();
        await dbContext.Database.MigrateAsync();
        
        // Initialize MongoDB collections and indexes
        var mongoContext = scope.ServiceProvider.GetRequiredService<IReadDbContext>();
        await mongoContext.InitializeAsync();
        
        // Seed initial data if needed
        await SeedInitialDataAsync(scope.ServiceProvider);
    }

    /// <summary>
    /// Seed initial data for the application
    /// </summary>
    private static async Task SeedInitialDataAsync(IServiceProvider serviceProvider)
    {
        // Implementation for seeding initial data
        // This could include default merchants, configuration data, etc.
        await Task.CompletedTask;
    }

    /// <summary>
    /// Validate repository configuration
    /// </summary>
    public static void ValidateRepositoryConfiguration(this IServiceCollection services)
    {
        var serviceProvider = services.BuildServiceProvider();
        
        try
        {
            // Validate that all required repositories can be resolved
            serviceProvider.GetRequiredService<IUnitOfWork>();
            serviceProvider.GetRequiredService<IReadDbContext>();
            
            // Add more validation as needed
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Repository configuration is invalid", ex);
        }
    }
}
