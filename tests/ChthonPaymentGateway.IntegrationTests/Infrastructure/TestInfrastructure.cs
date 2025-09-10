using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Testcontainers.MySql;
using Testcontainers.MongoDb;
using Testcontainers.Redis;
using ChthonPaymentGateway.Shared.Infrastructure.Persistence;

namespace ChthonPaymentGateway.IntegrationTests.Infrastructure;

/// <summary>
/// Custom web application factory for integration tests
/// Provides isolated test environment with test containers
/// </summary>
public class PaymentGatewayWebApplicationFactory<TStartup> : WebApplicationFactory<TStartup>
    where TStartup : class
{
    private MySqlContainer? _mySqlContainer;
    private MongoDbContainer? _mongoContainer;
    private RedisContainer? _redisContainer;

    public string MySqlConnectionString { get; private set; } = string.Empty;
    public string MongoConnectionString { get; private set; } = string.Empty;
    public string RedisConnectionString { get; private set; } = string.Empty;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove existing database contexts
            RemoveService<DbContextOptions<WriteDbContext>>(services);
            RemoveService<WriteDbContext>(services);

            // Add test database contexts
            services.AddDbContext<WriteDbContext>(options =>
            {
                options.UseMySql(MySqlConnectionString, ServerVersion.AutoDetect(MySqlConnectionString));
            });

            // Override MongoDB configuration
            services.Configure<MongoDbSettings>(options =>
            {
                options.ConnectionString = MongoConnectionString;
                options.DatabaseName = "payment_gateway_test";
            });

            // Override Redis configuration
            services.Configure<RedisSettings>(options =>
            {
                options.ConnectionString = RedisConnectionString;
            });

            // Add test-specific services
            services.AddSingleton<TestDataSeeder>();
            services.AddScoped<TestCleanupService>();
        });

        builder.UseEnvironment("Testing");
        
        // Reduce logging noise in tests
        builder.ConfigureLogging(logging =>
        {
            logging.ClearProviders();
            logging.AddConsole();
            logging.SetMinimumLevel(LogLevel.Warning);
        });
    }

    /// <summary>
    /// Initialize test containers before first test
    /// </summary>
    public async Task InitializeAsync()
    {
        // Start MySQL container
        _mySqlContainer = new MySqlBuilder()
            .WithDatabase("payment_gateway_test")
            .WithUsername("test_user")
            .WithPassword("test_password")
            .WithImage("mysql:8.0")
            .Build();

        await _mySqlContainer.StartAsync();
        MySqlConnectionString = _mySqlContainer.GetConnectionString();

        // Start MongoDB container
        _mongoContainer = new MongoDbBuilder()
            .WithImage("mongo:7.0")
            .WithUsername("test_user")
            .WithPassword("test_password")
            .Build();

        await _mongoContainer.StartAsync();
        MongoConnectionString = _mongoContainer.GetConnectionString();

        // Start Redis container
        _redisContainer = new RedisBuilder()
            .WithImage("redis:7.2-alpine")
            .Build();

        await _redisContainer.StartAsync();
        RedisConnectionString = _redisContainer.GetConnectionString();

        // Apply database migrations
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<WriteDbContext>();
        await dbContext.Database.MigrateAsync();

        // Seed test data
        var seeder = scope.ServiceProvider.GetRequiredService<TestDataSeeder>();
        await seeder.SeedAsync();
    }

    /// <summary>
    /// Cleanup test containers after tests
    /// </summary>
    public async Task CleanupAsync()
    {
        if (_mySqlContainer != null)
        {
            await _mySqlContainer.StopAsync();
            await _mySqlContainer.DisposeAsync();
        }

        if (_mongoContainer != null)
        {
            await _mongoContainer.StopAsync();
            await _mongoContainer.DisposeAsync();
        }

        if (_redisContainer != null)
        {
            await _redisContainer.StopAsync();
            await _redisContainer.DisposeAsync();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            CleanupAsync().GetAwaiter().GetResult();
        }
        base.Dispose(disposing);
    }

    private static void RemoveService<T>(IServiceCollection services)
    {
        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(T));
        if (descriptor != null)
        {
            services.Remove(descriptor);
        }
    }
}

/// <summary>
/// Configuration classes for test containers
/// </summary>
public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
}

public class RedisSettings
{
    public string ConnectionString { get; set; } = string.Empty;
}

/// <summary>
/// Test data seeder for consistent test scenarios
/// </summary>
public class TestDataSeeder
{
    private readonly WriteDbContext _dbContext;

    public TestDataSeeder(WriteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task SeedAsync()
    {
        // Clear existing data
        _dbContext.RemoveRange(_dbContext.ChangeTracker.Entries());
        await _dbContext.SaveChangesAsync();

        // Seed test merchants
        var testMerchants = CreateTestMerchants();
        _dbContext.AddRange(testMerchants);

        // Seed test orders
        var testOrders = CreateTestOrders(testMerchants);
        _dbContext.AddRange(testOrders);

        // Seed test payments
        var testPayments = CreateTestPayments(testOrders);
        _dbContext.AddRange(testPayments);

        await _dbContext.SaveChangesAsync();
    }

    private List<MerchantAggregate> CreateTestMerchants()
    {
        return new List<MerchantAggregate>
        {
            new()
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Name = "Test Merchant 1",
                Email = "merchant1@test.com",
                ApiKey = "test_api_key_1",
                Status = MerchantStatus.Active,
                KycStatus = KycStatus.Approved,
                CreatedAt = DateTime.UtcNow.AddDays(-30)
            },
            new()
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Name = "Test Merchant 2", 
                Email = "merchant2@test.com",
                ApiKey = "test_api_key_2",
                Status = MerchantStatus.Active,
                KycStatus = KycStatus.Approved,
                CreatedAt = DateTime.UtcNow.AddDays(-15)
            }
        };
    }

    private List<OrderAggregate> CreateTestOrders(List<MerchantAggregate> merchants)
    {
        return new List<OrderAggregate>
        {
            new()
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                MerchantId = merchants[0].Id,
                ExternalOrderId = "ORDER_001",
                Amount = 100.50m,
                Currency = "USD",
                Status = OrderStatus.Completed,
                Description = "Test Order 1",
                CreatedAt = DateTime.UtcNow.AddHours(-2),
                UpdatedAt = DateTime.UtcNow.AddHours(-1)
            },
            new()
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                MerchantId = merchants[1].Id,
                ExternalOrderId = "ORDER_002",
                Amount = 250.00m,
                Currency = "USD",
                Status = OrderStatus.Pending,
                Description = "Test Order 2",
                CreatedAt = DateTime.UtcNow.AddMinutes(-30),
                UpdatedAt = DateTime.UtcNow.AddMinutes(-30)
            }
        };
    }

    private List<PaymentAggregate> CreateTestPayments(List<OrderAggregate> orders)
    {
        return new List<PaymentAggregate>
        {
            new()
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555555"),
                OrderId = orders[0].Id,
                MerchantId = orders[0].MerchantId,
                Amount = orders[0].Amount,
                Currency = orders[0].Currency,
                Status = PaymentStatus.Completed,
                PaymentMethod = PaymentMethod.CreditCard,
                TransactionId = "TXN_001",
                GatewayTransactionId = "GTW_TXN_001",
                CreatedAt = DateTime.UtcNow.AddHours(-1)
            }
        };
    }
}

/// <summary>
/// Test cleanup service for database state management
/// </summary>
public class TestCleanupService
{
    private readonly WriteDbContext _dbContext;

    public TestCleanupService(WriteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Clean all test data from database
    /// </summary>
    public async Task CleanAllAsync()
    {
        // Remove in dependency order
        _dbContext.RemoveRange(await _dbContext.Set<PaymentAggregate>().ToListAsync());
        _dbContext.RemoveRange(await _dbContext.Set<OrderAggregate>().ToListAsync());
        _dbContext.RemoveRange(await _dbContext.Set<MerchantAggregate>().ToListAsync());
        
        await _dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Clean specific entity type
    /// </summary>
    public async Task CleanAsync<T>() where T : class
    {
        _dbContext.RemoveRange(await _dbContext.Set<T>().ToListAsync());
        await _dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Reset database to initial seed state
    /// </summary>
    public async Task ResetToSeedStateAsync()
    {
        await CleanAllAsync();
        
        var seeder = new TestDataSeeder(_dbContext);
        await seeder.SeedAsync();
    }
}

/// <summary>
/// Base class for integration tests
/// </summary>
public abstract class IntegrationTestBase : IClassFixture<PaymentGatewayWebApplicationFactory<Program>>, IAsyncLifetime
{
    protected readonly PaymentGatewayWebApplicationFactory<Program> Factory;
    protected readonly HttpClient Client;
    protected readonly IServiceScope Scope;

    protected IntegrationTestBase(PaymentGatewayWebApplicationFactory<Program> factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
        Scope = factory.Services.CreateScope();
    }

    /// <summary>
    /// Get service from DI container
    /// </summary>
    protected T GetService<T>() where T : notnull
    {
        return Scope.ServiceProvider.GetRequiredService<T>();
    }

    /// <summary>
    /// Get database context for direct database operations
    /// </summary>
    protected WriteDbContext GetDbContext()
    {
        return GetService<WriteDbContext>();
    }

    /// <summary>
    /// Get cleanup service for test isolation
    /// </summary>
    protected TestCleanupService GetCleanupService()
    {
        return GetService<TestCleanupService>();
    }

    /// <summary>
    /// Initialize test - called before each test method
    /// </summary>
    public virtual async Task InitializeAsync()
    {
        await Factory.InitializeAsync();
        
        // Reset to clean state before each test
        var cleanup = GetCleanupService();
        await cleanup.ResetToSeedStateAsync();
    }

    /// <summary>
    /// Cleanup test - called after each test method
    /// </summary>
    public virtual async Task DisposeAsync()
    {
        // Clean up test data after each test
        var cleanup = GetCleanupService();
        await cleanup.CleanAllAsync();
        
        Scope.Dispose();
        Client.Dispose();
    }
}

/// <summary>
/// Test utilities for common test operations
/// </summary>
public static class TestUtilities
{
    /// <summary>
    /// Create authenticated HTTP client with API key
    /// </summary>
    public static HttpClient CreateAuthenticatedClient(
        PaymentGatewayWebApplicationFactory<Program> factory, 
        string apiKey = "test_api_key_1")
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-API-Key", apiKey);
        return client;
    }

    /// <summary>
    /// Generate test correlation ID
    /// </summary>
    public static string GenerateCorrelationId()
    {
        return $"test_{Guid.NewGuid():N}";
    }

    /// <summary>
    /// Wait for async operation with timeout
    /// </summary>
    public static async Task<T> WaitForAsync<T>(
        Func<Task<T>> operation, 
        TimeSpan timeout, 
        TimeSpan? pollingInterval = null)
    {
        var interval = pollingInterval ?? TimeSpan.FromMilliseconds(100);
        var endTime = DateTime.UtcNow.Add(timeout);

        while (DateTime.UtcNow < endTime)
        {
            try
            {
                var result = await operation();
                if (result != null)
                {
                    return result;
                }
            }
            catch
            {
                // Continue polling on exceptions
            }

            await Task.Delay(interval);
        }

        throw new TimeoutException($"Operation timed out after {timeout}");
    }

    /// <summary>
    /// Assert that operation eventually succeeds
    /// </summary>
    public static async Task AssertEventuallyAsync(
        Func<Task<bool>> assertion,
        TimeSpan timeout,
        string? message = null)
    {
        var endTime = DateTime.UtcNow.Add(timeout);
        Exception? lastException = null;

        while (DateTime.UtcNow < endTime)
        {
            try
            {
                if (await assertion())
                {
                    return; // Success
                }
            }
            catch (Exception ex)
            {
                lastException = ex;
            }

            await Task.Delay(100);
        }

        var errorMessage = message ?? "Assertion failed within timeout period";
        if (lastException != null)
        {
            throw new AssertionException($"{errorMessage}. Last exception: {lastException.Message}", lastException);
        }

        throw new AssertionException(errorMessage);
    }
}

/// <summary>
/// Custom assertion exception for test failures
/// </summary>
public class AssertionException : Exception
{
    public AssertionException(string message) : base(message) { }
    public AssertionException(string message, Exception innerException) : base(message, innerException) { }
}
