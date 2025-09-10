using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ChthonPaymentGateway.Shared.Security.Authentication;

namespace ChthonPaymentGateway.Shared.Security.Controllers;

/// <summary>
/// Authentication controller providing JWT token and API key management endpoints
/// Handles secure authentication flows and token lifecycle management
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IApiKeyService _apiKeyService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IJwtTokenService jwtTokenService,
        IApiKeyService apiKeyService,
        ILogger<AuthController> logger)
    {
        _jwtTokenService = jwtTokenService;
        _apiKeyService = apiKeyService;
        _logger = logger;
    }

    /// <summary>
    /// Authenticate user and generate JWT token
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> LoginAsync([FromBody] LoginRequest request)
    {
        try
        {
            // In a real implementation, you would validate credentials against a user store
            // For this example, we'll use a simple validation
            if (!await ValidateCredentials(request.Username, request.Password))
            {
                _logger.LogWarning("Failed login attempt for username {Username}", request.Username);
                return Unauthorized(new { error = "Invalid credentials" });
            }

            // Generate JWT token
            var userId = Guid.NewGuid().ToString(); // In real app, get from user store
            var role = "Merchant"; // In real app, get user's actual role
            var additionalClaims = new Dictionary<string, string>
            {
                { "merchant_id", request.MerchantId ?? userId }
            };

            var token = await _jwtTokenService.GenerateTokenAsync(userId, request.Username, role, additionalClaims);

            _logger.LogInformation("User {Username} authenticated successfully", request.Username);

            return Ok(new LoginResponse
            {
                AccessToken = token,
                TokenType = "Bearer",
                ExpiresIn = 3600, // 1 hour
                Username = request.Username,
                MerchantId = request.MerchantId ?? userId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during authentication for username {Username}", request.Username);
            return StatusCode(500, new { error = "Authentication service unavailable" });
        }
    }

    /// <summary>
    /// Refresh an existing JWT token
    /// </summary>
    [HttpPost("refresh")]
    [Authorize]
    public async Task<ActionResult<RefreshTokenResponse>> RefreshTokenAsync([FromBody] RefreshTokenRequest request)
    {
        try
        {
            var newToken = await _jwtTokenService.RefreshTokenAsync(request.Token);
            
            return Ok(new RefreshTokenResponse
            {
                AccessToken = newToken,
                TokenType = "Bearer",
                ExpiresIn = 3600
            });
        }
        catch (SecurityTokenValidationException ex)
        {
            _logger.LogWarning(ex, "Invalid token provided for refresh");
            return Unauthorized(new { error = "Invalid token" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing token");
            return StatusCode(500, new { error = "Token refresh failed" });
        }
    }

    /// <summary>
    /// Revoke a JWT token (logout)
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> LogoutAsync([FromBody] LogoutRequest request)
    {
        try
        {
            await _jwtTokenService.RevokeTokenAsync(request.Token);
            
            _logger.LogInformation("User logged out successfully");
            return Ok(new { message = "Logged out successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during logout");
            return StatusCode(500, new { error = "Logout failed" });
        }
    }

    private async Task<bool> ValidateCredentials(string username, string password)
    {
        // In a real implementation:
        // 1. Hash the provided password
        // 2. Compare with stored hash from database
        // 3. Implement account lockout, brute force protection, etc.
        
        // For demo purposes, accept any username with password "password"
        await Task.Delay(100); // Simulate database lookup
        return password == "password";
    }
}

/// <summary>
/// API Key management controller for merchants to manage their API keys
/// </summary>
[ApiController]
[Route("api/merchants/{merchantId}/[controller]")]
[Authorize(Policy = "MerchantOwnership")]
[Produces("application/json")]
public class ApiKeysController : ControllerBase
{
    private readonly IApiKeyService _apiKeyService;
    private readonly ILogger<ApiKeysController> _logger;

    public ApiKeysController(IApiKeyService apiKeyService, ILogger<ApiKeysController> logger)
    {
        _apiKeyService = apiKeyService;
        _logger = logger;
    }

    /// <summary>
    /// Create a new API key for the merchant
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<CreateApiKeyResponse>> CreateApiKeyAsync(
        [FromRoute] string merchantId,
        [FromBody] CreateApiKeyRequest request)
    {
        try
        {
            var apiKey = await _apiKeyService.GenerateApiKeyAsync(
                merchantId, 
                request.Name, 
                request.Permissions ?? ApiKeyPermissions.ReadOnly,
                request.ExpiresAt);

            return Ok(new CreateApiKeyResponse
            {
                ApiKeyId = apiKey.Id,
                ApiKey = apiKey.KeyValue!, // Only returned once
                Name = apiKey.Name,
                Permissions = apiKey.Permissions,
                CreatedAt = apiKey.CreatedAt,
                ExpiresAt = apiKey.ExpiresAt
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create API key for merchant {MerchantId}", merchantId);
            return StatusCode(500, new { error = "Failed to create API key" });
        }
    }

    /// <summary>
    /// Get all API keys for the merchant (without key values)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ApiKeyInfo>>> GetApiKeysAsync([FromRoute] string merchantId)
    {
        try
        {
            var apiKeys = await _apiKeyService.GetMerchantApiKeysAsync(merchantId);
            
            var apiKeyInfos = apiKeys.Select(k => new ApiKeyInfo
            {
                Id = k.Id,
                Name = k.Name,
                Permissions = k.Permissions,
                IsActive = k.IsActive,
                CreatedAt = k.CreatedAt,
                ExpiresAt = k.ExpiresAt,
                LastUsedAt = k.LastUsedAt,
                UsageCount = k.UsageCount
            });

            return Ok(apiKeyInfos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get API keys for merchant {MerchantId}", merchantId);
            return StatusCode(500, new { error = "Failed to retrieve API keys" });
        }
    }

    /// <summary>
    /// Update API key permissions
    /// </summary>
    [HttpPatch("{apiKeyId}/permissions")]
    public async Task<IActionResult> UpdatePermissionsAsync(
        [FromRoute] string merchantId,
        [FromRoute] string apiKeyId,
        [FromBody] UpdateApiKeyPermissionsRequest request)
    {
        try
        {
            var success = await _apiKeyService.UpdateApiKeyPermissionsAsync(apiKeyId, request.Permissions);
            
            if (!success)
            {
                return NotFound(new { error = "API key not found" });
            }

            return Ok(new { message = "Permissions updated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update permissions for API key {ApiKeyId}", apiKeyId);
            return StatusCode(500, new { error = "Failed to update permissions" });
        }
    }

    /// <summary>
    /// Revoke an API key
    /// </summary>
    [HttpDelete("{apiKeyId}")]
    public async Task<IActionResult> RevokeApiKeyAsync(
        [FromRoute] string merchantId,
        [FromRoute] string apiKeyId)
    {
        try
        {
            var success = await _apiKeyService.RevokeApiKeyAsync(apiKeyId);
            
            if (!success)
            {
                return NotFound(new { error = "API key not found" });
            }

            return Ok(new { message = "API key revoked successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to revoke API key {ApiKeyId}", apiKeyId);
            return StatusCode(500, new { error = "Failed to revoke API key" });
        }
    }
}

// Request/Response DTOs
public class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? MerchantId { get; set; }
}

public class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = string.Empty;
    public int ExpiresIn { get; set; }
    public string Username { get; set; } = string.Empty;
    public string MerchantId { get; set; } = string.Empty;
}

public class RefreshTokenRequest
{
    public string Token { get; set; } = string.Empty;
}

public class RefreshTokenResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = string.Empty;
    public int ExpiresIn { get; set; }
}

public class LogoutRequest
{
    public string Token { get; set; } = string.Empty;
}

public class CreateApiKeyRequest
{
    public string Name { get; set; } = string.Empty;
    public ApiKeyPermissions? Permissions { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

public class CreateApiKeyResponse
{
    public string ApiKeyId { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ApiKeyPermissions Permissions { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

public class ApiKeyInfo
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ApiKeyPermissions Permissions { get; set; } = new();
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public long UsageCount { get; set; }
}

public class UpdateApiKeyPermissionsRequest
{
    public ApiKeyPermissions Permissions { get; set; } = new();
}
