using ChthonPaymentGateway.Shared.Application.Services;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace ChthonPaymentGateway.Shared.Infrastructure.Services;

/// <summary>
/// HTTP context-based implementation of current user service
/// Extracts user information from HTTP context claims principal
/// </summary>
public class HttpCurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    
    public HttpCurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
    }

    /// <summary>
    /// Gets the current user's unique identifier from claims
    /// </summary>
    public string? UserId => GetClaimValue(ClaimTypes.NameIdentifier) ?? 
                            GetClaimValue("sub") ?? 
                            GetClaimValue("user_id");

    /// <summary>
    /// Gets the current user's username or email
    /// </summary>
    public string? Username => GetClaimValue(ClaimTypes.Name) ?? 
                              GetClaimValue("preferred_username") ?? 
                              GetClaimValue(ClaimTypes.Email);

    /// <summary>
    /// Gets the current user's display name
    /// </summary>
    public string? DisplayName => GetClaimValue(ClaimTypes.GivenName) ?? 
                                 GetClaimValue("name") ?? 
                                 GetClaimValue("display_name") ?? 
                                 Username;

    /// <summary>
    /// Gets the current user's tenant/organization identifier
    /// </summary>
    public string? TenantId => GetClaimValue("tenant_id") ?? 
                              GetClaimValue("org_id") ?? 
                              GetClaimValue("organization");

    /// <summary>
    /// Checks if the user is authenticated
    /// </summary>
    public bool IsAuthenticated => _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;

    /// <summary>
    /// Gets the current user's IP address
    /// </summary>
    public string? IpAddress => _httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress?.ToString() ??
                               _httpContextAccessor.HttpContext?.Request?.Headers["X-Forwarded-For"].FirstOrDefault() ??
                               _httpContextAccessor.HttpContext?.Request?.Headers["X-Real-IP"].FirstOrDefault();

    /// <summary>
    /// Gets the current user's user agent string
    /// </summary>
    public string? UserAgent => _httpContextAccessor.HttpContext?.Request?.Headers["User-Agent"].FirstOrDefault();

    /// <summary>
    /// Checks if the user has the specified role
    /// </summary>
    public bool IsInRole(string role)
    {
        if (string.IsNullOrWhiteSpace(role))
            return false;

        return _httpContextAccessor.HttpContext?.User?.IsInRole(role) ?? false;
    }

    /// <summary>
    /// Gets the value of a specific claim
    /// </summary>
    public string? GetClaimValue(string claimType)
    {
        if (string.IsNullOrWhiteSpace(claimType))
            return null;

        return _httpContextAccessor.HttpContext?.User?.FindFirst(claimType)?.Value;
    }

    /// <summary>
    /// Gets all claims for the current user
    /// </summary>
    public IDictionary<string, string> GetAllClaims()
    {
        var claims = new Dictionary<string, string>();
        
        var userClaims = _httpContextAccessor.HttpContext?.User?.Claims;
        if (userClaims != null)
        {
            foreach (var claim in userClaims)
            {
                // Handle multiple claims with the same type by concatenating values
                if (claims.ContainsKey(claim.Type))
                {
                    claims[claim.Type] = $"{claims[claim.Type]}, {claim.Value}";
                }
                else
                {
                    claims[claim.Type] = claim.Value;
                }
            }
        }

        return claims;
    }
}
