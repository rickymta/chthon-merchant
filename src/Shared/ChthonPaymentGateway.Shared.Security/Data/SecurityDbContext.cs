using ChthonPaymentGateway.Shared.Security.Authentication;
using Microsoft.EntityFrameworkCore;

namespace ChthonPaymentGateway.Shared.Security.Data;

/// <summary>
/// Entity Framework implementation of API Key repository
/// Handles secure storage and retrieval of API keys with proper indexing and caching
/// </summary>
public class ApiKeyRepository : IApiKeyRepository
{
    private readonly SecurityDbContext _context;
    private readonly ILogger<ApiKeyRepository> _logger;

    public ApiKeyRepository(SecurityDbContext context, ILogger<ApiKeyRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ApiKey> CreateAsync(ApiKey apiKey)
    {
        try
        {
            var entity = new ApiKeyEntity
            {
                Id = apiKey.Id,
                MerchantId = apiKey.MerchantId,
                Name = apiKey.Name,
                KeyHash = apiKey.KeyHash,
                IsActive = apiKey.IsActive,
                CreatedAt = apiKey.CreatedAt,
                ExpiresAt = apiKey.ExpiresAt,
                LastUsedAt = apiKey.LastUsedAt,
                UsageCount = apiKey.UsageCount,
                // Serialize permissions to JSON
                PermissionsJson = System.Text.Json.JsonSerializer.Serialize(apiKey.Permissions)
            };

            _context.ApiKeys.Add(entity);
            await _context.SaveChangesAsync();

            _logger.LogInformation("API key created with ID {ApiKeyId} for merchant {MerchantId}", 
                                   apiKey.Id, apiKey.MerchantId);

            return apiKey;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create API key for merchant {MerchantId}", apiKey.MerchantId);
            throw;
        }
    }

    public async Task<ApiKey?> GetByIdAsync(string id)
    {
        try
        {
            var entity = await _context.ApiKeys
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.Id == id);

            return entity != null ? MapToApiKey(entity) : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get API key by ID {ApiKeyId}", id);
            throw;
        }
    }

    public async Task<ApiKey?> GetByHashAsync(string keyHash)
    {
        try
        {
            var entity = await _context.ApiKeys
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.KeyHash == keyHash);

            return entity != null ? MapToApiKey(entity) : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get API key by hash");
            throw;
        }
    }

    public async Task<IEnumerable<ApiKey>> GetByMerchantIdAsync(string merchantId)
    {
        try
        {
            var entities = await _context.ApiKeys
                .AsNoTracking()
                .Where(k => k.MerchantId == merchantId)
                .OrderByDescending(k => k.CreatedAt)
                .ToListAsync();

            return entities.Select(MapToApiKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get API keys for merchant {MerchantId}", merchantId);
            throw;
        }
    }

    public async Task<bool> UpdatePermissionsAsync(string id, ApiKeyPermissions permissions)
    {
        try
        {
            var entity = await _context.ApiKeys.FindAsync(id);
            if (entity == null) return false;

            entity.PermissionsJson = System.Text.Json.JsonSerializer.Serialize(permissions);
            entity.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update permissions for API key {ApiKeyId}", id);
            throw;
        }
    }

    public async Task<bool> DeactivateAsync(string id)
    {
        try
        {
            var entity = await _context.ApiKeys.FindAsync(id);
            if (entity == null) return false;

            entity.IsActive = false;
            entity.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to deactivate API key {ApiKeyId}", id);
            throw;
        }
    }

    public async Task<bool> UpdateLastUsedAsync(string id, DateTime lastUsedAt)
    {
        try
        {
            var entity = await _context.ApiKeys.FindAsync(id);
            if (entity == null) return false;

            entity.LastUsedAt = lastUsedAt;
            entity.UsageCount++;
            entity.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update last used time for API key {ApiKeyId}", id);
            throw;
        }
    }

    private static ApiKey MapToApiKey(ApiKeyEntity entity)
    {
        var permissions = !string.IsNullOrEmpty(entity.PermissionsJson)
            ? System.Text.Json.JsonSerializer.Deserialize<ApiKeyPermissions>(entity.PermissionsJson) 
              ?? new ApiKeyPermissions()
            : new ApiKeyPermissions();

        return new ApiKey
        {
            Id = entity.Id,
            MerchantId = entity.MerchantId,
            Name = entity.Name,
            KeyHash = entity.KeyHash,
            Permissions = permissions,
            IsActive = entity.IsActive,
            CreatedAt = entity.CreatedAt,
            ExpiresAt = entity.ExpiresAt,
            LastUsedAt = entity.LastUsedAt,
            UsageCount = entity.UsageCount
        };
    }
}

/// <summary>
/// Entity Framework entity for API Key storage
/// </summary>
public class ApiKeyEntity
{
    public string Id { get; set; } = string.Empty;
    public string MerchantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string KeyHash { get; set; } = string.Empty;
    public string PermissionsJson { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public long UsageCount { get; set; }
}

/// <summary>
/// Security-specific database context for authentication and authorization data
/// </summary>
public class SecurityDbContext : DbContext
{
    public SecurityDbContext(DbContextOptions<SecurityDbContext> options) : base(options)
    {
    }

    public DbSet<ApiKeyEntity> ApiKeys { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure ApiKey entity
        modelBuilder.Entity<ApiKeyEntity>(entity =>
        {
            entity.ToTable("api_keys");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(e => e.MerchantId)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(e => e.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.KeyHash)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.PermissionsJson)
                .HasColumnType("TEXT")
                .IsRequired();

            entity.Property(e => e.IsActive)
                .HasDefaultValue(true);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP");

            entity.Property(e => e.UsageCount)
                .HasDefaultValue(0);

            // Indexes
            entity.HasIndex(e => e.KeyHash)
                .IsUnique()
                .HasDatabaseName("IX_ApiKeys_KeyHash");

            entity.HasIndex(e => e.MerchantId)
                .HasDatabaseName("IX_ApiKeys_MerchantId");

            entity.HasIndex(e => new { e.MerchantId, e.IsActive })
                .HasDatabaseName("IX_ApiKeys_MerchantId_IsActive");

            entity.HasIndex(e => e.ExpiresAt)
                .HasDatabaseName("IX_ApiKeys_ExpiresAt");
        });
    }
}

/// <summary>
/// Extension methods for security data configuration
/// </summary>
public static class SecurityDataExtensions
{
    public static IServiceCollection AddSecurityData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<SecurityDbContext>(options =>
            options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString), mySqlOptions =>
            {
                mySqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorNumbersToAdd: null);
                mySqlOptions.CommandTimeout(30);
            }));

        services.AddScoped<IApiKeyRepository, ApiKeyRepository>();

        return services;
    }

    public static async Task<IServiceProvider> MigrateSecurityDatabase(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        
        try
        {
            await context.Database.MigrateAsync();
        }
        catch (Exception ex)
        {
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<SecurityDbContext>>();
            logger.LogError(ex, "Failed to migrate security database");
            throw;
        }

        return serviceProvider;
    }
}
