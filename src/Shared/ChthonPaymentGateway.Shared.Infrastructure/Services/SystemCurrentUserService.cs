using ChthonPaymentGateway.Shared.Application.Services;

namespace ChthonPaymentGateway.Shared.Infrastructure.Services;

/// <summary>
/// System context implementation of current user service
/// Used for background processes, scheduled jobs, and system operations
/// </summary>
public class SystemCurrentUserService : ICurrentUserService
{
    public string? UserId => "system";
    public string? Username => "system";
    public string? DisplayName => "System Process";
    public string? TenantId => null;
    public bool IsAuthenticated => true;
    public string? IpAddress => "127.0.0.1";
    public string? UserAgent => "System/1.0";

    public bool IsInRole(string role)
    {
        // System user has all roles
        return true;
    }

    public string? GetClaimValue(string claimType)
    {
        return claimType switch
        {
            "sub" or "user_id" => UserId,
            "name" or "preferred_username" => Username,
            "display_name" => DisplayName,
            _ => null
        };
    }

    public IDictionary<string, string> GetAllClaims()
    {
        return new Dictionary<string, string>
        {
            ["sub"] = UserId ?? string.Empty,
            ["name"] = Username ?? string.Empty,
            ["display_name"] = DisplayName ?? string.Empty,
            ["role"] = "system"
        };
    }
}
