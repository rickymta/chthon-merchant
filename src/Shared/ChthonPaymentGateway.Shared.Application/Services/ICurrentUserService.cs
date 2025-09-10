namespace ChthonPaymentGateway.Shared.Application.Services;

/// <summary>
/// Service for accessing current user context information
/// Provides user identity and claims for audit trails and authorization
/// </summary>
public interface ICurrentUserService
{
    /// <summary>
    /// Gets the current user's unique identifier
    /// </summary>
    string? UserId { get; }

    /// <summary>
    /// Gets the current user's username or email
    /// </summary>
    string? Username { get; }

    /// <summary>
    /// Gets the current user's display name
    /// </summary>
    string? DisplayName { get; }

    /// <summary>
    /// Gets the current user's tenant/organization identifier
    /// </summary>
    string? TenantId { get; }

    /// <summary>
    /// Checks if the user is authenticated
    /// </summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// Checks if the user has the specified role
    /// </summary>
    bool IsInRole(string role);

    /// <summary>
    /// Gets the value of a specific claim
    /// </summary>
    string? GetClaimValue(string claimType);

    /// <summary>
    /// Gets all claims for the current user
    /// </summary>
    IDictionary<string, string> GetAllClaims();

    /// <summary>
    /// Gets the current user's IP address
    /// </summary>
    string? IpAddress { get; }

    /// <summary>
    /// Gets the current user's user agent string
    /// </summary>
    string? UserAgent { get; }
}
