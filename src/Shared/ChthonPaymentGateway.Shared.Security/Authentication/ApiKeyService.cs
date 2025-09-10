using System.Security.Cryptography;
using System.Text;

namespace ChthonPaymentGateway.Shared.Security.Authentication;

/// <summary>
/// API Key authentication service for merchant and system-to-system authentication
/// Provides secure API key generation, validation, and management
/// </summary>
public interface IApiKeyService
{
    Task<ApiKey> GenerateApiKeyAsync(string merchantId, string name, ApiKeyPermissions permissions, DateTime? expiresAt = null);
    Task<ApiKeyValidationResult> ValidateApiKeyAsync(string keyValue);
    Task<bool> RevokeApiKeyAsync(string keyId);
    Task<IEnumerable<ApiKey>> GetMerchantApiKeysAsync(string merchantId);
    Task<ApiKey?> GetApiKeyAsync(string keyId);
    Task<bool> UpdateApiKeyPermissionsAsync(string keyId, ApiKeyPermissions permissions);
}

public class ApiKeyService : IApiKeyService
{
    private readonly IApiKeyRepository _apiKeyRepository;
    private readonly IDistributedCache _cache;
    private readonly ILogger<ApiKeyService> _logger;
    private const int KeyLength = 64;
    private const string CacheKeyPrefix = "apikey:";

    public ApiKeyService(
        IApiKeyRepository apiKeyRepository,
        IDistributedCache cache,
        ILogger<ApiKeyService> logger)
    {
        _apiKeyRepository = apiKeyRepository;
        _cache = cache;
        _logger = logger;
    }

    public async Task<ApiKey> GenerateApiKeyAsync(string merchantId, string name, 
                                                  ApiKeyPermissions permissions, DateTime? expiresAt = null)
    {
        try
        {
            // Generate secure API key
            var keyValue = GenerateSecureApiKey();
            var keyHash = HashApiKey(keyValue);

            var apiKey = new ApiKey
            {
                Id = Guid.NewGuid().ToString(),
                MerchantId = merchantId,
                Name = name,
                KeyHash = keyHash,
                Permissions = permissions,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = expiresAt,
                IsActive = true,
                LastUsedAt = null,
                UsageCount = 0
            };

            await _apiKeyRepository.CreateAsync(apiKey);

            _logger.LogInformation("API key created for merchant {MerchantId} with name {Name}", 
                                   merchantId, name);

            // Return API key with the actual key value (only time it's returned in plain text)
            apiKey.KeyValue = keyValue;
            return apiKey;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate API key for merchant {MerchantId}", merchantId);
            throw;
        }
    }

    public async Task<ApiKeyValidationResult> ValidateApiKeyAsync(string keyValue)
    {
        try
        {
            var keyHash = HashApiKey(keyValue);
            var cacheKey = $"{CacheKeyPrefix}{keyHash}";

            // Try to get from cache first
            var cachedResult = await _cache.GetStringAsync(cacheKey);
            if (cachedResult != null)
            {
                var cached = System.Text.Json.JsonSerializer.Deserialize<ApiKeyValidationResult>(cachedResult);
                if (cached != null && !cached.IsValid)
                {
                    return cached; // Return cached invalid result
                }
            }

            var apiKey = await _apiKeyRepository.GetByHashAsync(keyHash);
            
            var result = new ApiKeyValidationResult();

            if (apiKey == null)
            {
                result.IsValid = false;
                result.ErrorMessage = "Invalid API key";
                await CacheValidationResult(cacheKey, result, TimeSpan.FromMinutes(5));
                return result;
            }

            if (!apiKey.IsActive)
            {
                result.IsValid = false;
                result.ErrorMessage = "API key is inactive";
                await CacheValidationResult(cacheKey, result, TimeSpan.FromMinutes(5));
                return result;
            }

            if (apiKey.ExpiresAt.HasValue && apiKey.ExpiresAt.Value <= DateTime.UtcNow)
            {
                result.IsValid = false;
                result.ErrorMessage = "API key has expired";
                await CacheValidationResult(cacheKey, result, TimeSpan.FromMinutes(5));
                return result;
            }

            result.IsValid = true;
            result.ApiKey = apiKey;
            result.MerchantId = apiKey.MerchantId;
            result.Permissions = apiKey.Permissions;

            // Update usage statistics (fire and forget)
            _ = Task.Run(async () =>
            {
                try
                {
                    await _apiKeyRepository.UpdateLastUsedAsync(apiKey.Id, DateTime.UtcNow);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to update API key usage statistics for {KeyId}", apiKey.Id);
                }
            });

            // Cache valid result for shorter time to ensure fresh permission checks
            await CacheValidationResult(cacheKey, result, TimeSpan.FromMinutes(2));

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to validate API key");
            return new ApiKeyValidationResult
            {
                IsValid = false,
                ErrorMessage = "Internal error during API key validation"
            };
        }
    }

    public async Task<bool> RevokeApiKeyAsync(string keyId)
    {
        try
        {
            var success = await _apiKeyRepository.DeactivateAsync(keyId);
            if (success)
            {
                _logger.LogInformation("API key {KeyId} revoked successfully", keyId);
                // Clear any cached validation results
                await _cache.RemoveAsync($"{CacheKeyPrefix}*");
            }
            return success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to revoke API key {KeyId}", keyId);
            return false;
        }
    }

    public async Task<IEnumerable<ApiKey>> GetMerchantApiKeysAsync(string merchantId)
    {
        return await _apiKeyRepository.GetByMerchantIdAsync(merchantId);
    }

    public async Task<ApiKey?> GetApiKeyAsync(string keyId)
    {
        return await _apiKeyRepository.GetByIdAsync(keyId);
    }

    public async Task<bool> UpdateApiKeyPermissionsAsync(string keyId, ApiKeyPermissions permissions)
    {
        try
        {
            var success = await _apiKeyRepository.UpdatePermissionsAsync(keyId, permissions);
            if (success)
            {
                _logger.LogInformation("API key {KeyId} permissions updated", keyId);
                // Clear cached validation results to force permission refresh
                await _cache.RemoveAsync($"{CacheKeyPrefix}*");
            }
            return success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update permissions for API key {KeyId}", keyId);
            return false;
        }
    }

    private static string GenerateSecureApiKey()
    {
        using var rng = RandomNumberGenerator.Create();
        var bytes = new byte[KeyLength];
        rng.GetBytes(bytes);
        
        // Convert to base64 and make URL-safe
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    private static string HashApiKey(string keyValue)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(keyValue));
        return Convert.ToBase64String(hashedBytes);
    }

    private async Task CacheValidationResult(string cacheKey, ApiKeyValidationResult result, TimeSpan expiry)
    {
        try
        {
            var json = System.Text.Json.JsonSerializer.Serialize(result);
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expiry
            };
            await _cache.SetStringAsync(cacheKey, json, options);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cache API key validation result");
        }
    }
}

/// <summary>
/// API Key entity representing a merchant's authentication key
/// </summary>
public class ApiKey
{
    public string Id { get; set; } = string.Empty;
    public string MerchantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string KeyHash { get; set; } = string.Empty;
    public string? KeyValue { get; set; } // Only populated during generation
    public ApiKeyPermissions Permissions { get; set; } = new();
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public long UsageCount { get; set; }
}

/// <summary>
/// API Key permissions defining what operations the key can perform
/// </summary>
public class ApiKeyPermissions
{
    public bool CanReadOrders { get; set; }
    public bool CanCreateOrders { get; set; }
    public bool CanUpdateOrders { get; set; }
    public bool CanProcessPayments { get; set; }
    public bool CanRefundPayments { get; set; }
    public bool CanViewReports { get; set; }
    public bool CanManageWebhooks { get; set; }
    public bool CanViewAnalytics { get; set; }
    public List<string> AllowedIpAddresses { get; set; } = new();
    public List<string> RestrictedEndpoints { get; set; } = new();

    public static ApiKeyPermissions ReadOnly => new()
    {
        CanReadOrders = true,
        CanViewReports = true,
        CanViewAnalytics = true
    };

    public static ApiKeyPermissions FullAccess => new()
    {
        CanReadOrders = true,
        CanCreateOrders = true,
        CanUpdateOrders = true,
        CanProcessPayments = true,
        CanRefundPayments = true,
        CanViewReports = true,
        CanManageWebhooks = true,
        CanViewAnalytics = true
    };
}

/// <summary>
/// Result of API Key validation
/// </summary>
public class ApiKeyValidationResult
{
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
    public ApiKey? ApiKey { get; set; }
    public string? MerchantId { get; set; }
    public ApiKeyPermissions? Permissions { get; set; }
}

/// <summary>
/// Repository interface for API Key data operations
/// </summary>
public interface IApiKeyRepository
{
    Task<ApiKey> CreateAsync(ApiKey apiKey);
    Task<ApiKey?> GetByIdAsync(string id);
    Task<ApiKey?> GetByHashAsync(string keyHash);
    Task<IEnumerable<ApiKey>> GetByMerchantIdAsync(string merchantId);
    Task<bool> UpdatePermissionsAsync(string id, ApiKeyPermissions permissions);
    Task<bool> DeactivateAsync(string id);
    Task<bool> UpdateLastUsedAsync(string id, DateTime lastUsedAt);
}
