using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace ChthonPaymentGateway.Shared.Security.Authentication;

/// <summary>
/// JWT Token service for creating and validating authentication tokens
/// Handles secure token generation with proper claims and expiration
/// </summary>
public interface IJwtTokenService
{
    Task<string> GenerateTokenAsync(string userId, string username, string role, IDictionary<string, string>? additionalClaims = null);
    Task<ClaimsPrincipal?> ValidateTokenAsync(string token);
    Task<bool> IsTokenValidAsync(string token);
    Task<string> RefreshTokenAsync(string token);
    Task RevokeTokenAsync(string token);
}

public class JwtTokenService : IJwtTokenService
{
    private readonly JwtSecurityTokenHandler _tokenHandler;
    private readonly ITokenBlacklistService _blacklistService;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<JwtTokenService> _logger;

    public JwtTokenService(
        ITokenBlacklistService blacklistService,
        JwtSettings jwtSettings,
        ILogger<JwtTokenService> logger)
    {
        _tokenHandler = new JwtSecurityTokenHandler();
        _blacklistService = blacklistService;
        _jwtSettings = jwtSettings;
        _logger = logger;
    }

    public async Task<string> GenerateTokenAsync(string userId, string username, string role, 
                                                 IDictionary<string, string>? additionalClaims = null)
    {
        try
        {
            var tokenId = Guid.NewGuid().ToString();
            var issuedAt = DateTime.UtcNow;
            var expires = issuedAt.Add(_jwtSettings.AccessTokenExpiry);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Jti, tokenId),
                new(JwtRegisteredClaimNames.Sub, userId),
                new(JwtRegisteredClaimNames.UniqueName, username),
                new(ClaimTypes.Role, role),
                new(JwtRegisteredClaimNames.Iat, new DateTimeOffset(issuedAt).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
                new("user_id", userId),
                new("username", username)
            };

            // Add additional claims if provided
            if (additionalClaims != null)
            {
                foreach (var claim in additionalClaims)
                {
                    claims.Add(new Claim(claim.Key, claim.Value));
                }
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = expires,
                SigningCredentials = credentials,
                Issuer = _jwtSettings.Issuer,
                Audience = _jwtSettings.Audience,
                NotBefore = issuedAt
            };

            var token = _tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = _tokenHandler.WriteToken(token);

            _logger.LogInformation("JWT token generated for user {UserId} with expiry {Expires}", 
                                   userId, expires);

            return tokenString;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate JWT token for user {UserId}", userId);
            throw;
        }
    }

    public async Task<ClaimsPrincipal?> ValidateTokenAsync(string token)
    {
        try
        {
            // Check if token is blacklisted
            if (await _blacklistService.IsBlacklistedAsync(token))
            {
                _logger.LogWarning("Attempted to validate blacklisted token");
                return null;
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateIssuer = true,
                ValidIssuer = _jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = _jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(5), // Allow 5 minute clock skew
                RequireExpirationTime = true,
                RequireSignedTokens = true
            };

            var principal = _tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);

            if (validatedToken is not JwtSecurityToken jwtToken || 
                !jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
            {
                _logger.LogWarning("Invalid JWT token algorithm");
                return null;
            }

            return principal;
        }
        catch (SecurityTokenExpiredException)
        {
            _logger.LogWarning("JWT token has expired");
            return null;
        }
        catch (SecurityTokenValidationException ex)
        {
            _logger.LogWarning(ex, "JWT token validation failed");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during JWT token validation");
            return null;
        }
    }

    public async Task<bool> IsTokenValidAsync(string token)
    {
        var principal = await ValidateTokenAsync(token);
        return principal != null;
    }

    public async Task<string> RefreshTokenAsync(string token)
    {
        var principal = await ValidateTokenAsync(token);
        if (principal == null)
        {
            throw new SecurityTokenValidationException("Invalid token for refresh");
        }

        var userId = principal.FindFirst("user_id")?.Value 
                    ?? throw new SecurityTokenValidationException("Missing user_id in token");
        var username = principal.FindFirst("username")?.Value 
                      ?? throw new SecurityTokenValidationException("Missing username in token");
        var role = principal.FindFirst(ClaimTypes.Role)?.Value 
                  ?? throw new SecurityTokenValidationException("Missing role in token");

        // Extract additional claims (excluding standard ones)
        var additionalClaims = principal.Claims
            .Where(c => !IsStandardClaim(c.Type))
            .ToDictionary(c => c.Type, c => c.Value);

        // Blacklist the old token
        await _blacklistService.BlacklistTokenAsync(token);

        // Generate new token
        return await GenerateTokenAsync(userId, username, role, additionalClaims);
    }

    public async Task RevokeTokenAsync(string token)
    {
        await _blacklistService.BlacklistTokenAsync(token);
        _logger.LogInformation("JWT token revoked");
    }

    private static bool IsStandardClaim(string claimType)
    {
        return claimType switch
        {
            JwtRegisteredClaimNames.Jti => true,
            JwtRegisteredClaimNames.Sub => true,
            JwtRegisteredClaimNames.UniqueName => true,
            JwtRegisteredClaimNames.Iat => true,
            ClaimTypes.Role => true,
            "user_id" => true,
            "username" => true,
            _ => false
        };
    }
}

/// <summary>
/// Service for managing blacklisted tokens (revoked tokens)
/// Uses Redis for fast lookups and automatic expiration
/// </summary>
public interface ITokenBlacklistService
{
    Task BlacklistTokenAsync(string token);
    Task<bool> IsBlacklistedAsync(string token);
    Task ClearExpiredTokensAsync();
}

public class TokenBlacklistService : ITokenBlacklistService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<TokenBlacklistService> _logger;
    private readonly JwtSettings _jwtSettings;

    public TokenBlacklistService(
        IDistributedCache cache,
        ILogger<TokenBlacklistService> logger,
        JwtSettings jwtSettings)
    {
        _cache = cache;
        _logger = logger;
        _jwtSettings = jwtSettings;
    }

    public async Task BlacklistTokenAsync(string token)
    {
        try
        {
            var key = GetBlacklistKey(token);
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = _jwtSettings.AccessTokenExpiry
            };

            await _cache.SetStringAsync(key, DateTime.UtcNow.ToString("O"), options);
            _logger.LogInformation("Token blacklisted successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to blacklist token");
            throw;
        }
    }

    public async Task<bool> IsBlacklistedAsync(string token)
    {
        try
        {
            var key = GetBlacklistKey(token);
            var result = await _cache.GetStringAsync(key);
            return !string.IsNullOrEmpty(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check token blacklist status");
            // On error, assume token is not blacklisted to avoid blocking valid requests
            return false;
        }
    }

    public async Task ClearExpiredTokensAsync()
    {
        // Redis automatically handles expiration, but this method exists for other cache implementations
        _logger.LogInformation("Token blacklist cleanup completed (Redis handles automatic expiration)");
        await Task.CompletedTask;
    }

    private static string GetBlacklistKey(string token)
    {
        // Use hash of token for key to avoid storing full token in cache key
        var hash = System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return $"blacklisted_token:{Convert.ToHexString(hash)}";
    }
}

/// <summary>
/// JWT configuration settings
/// </summary>
public class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public TimeSpan AccessTokenExpiry { get; set; } = TimeSpan.FromHours(1);
    public TimeSpan RefreshTokenExpiry { get; set; } = TimeSpan.FromDays(7);
}
