using ChthonPaymentGateway.Shared.Application.Services;
using Microsoft.AspNetCore.Http;

namespace ChthonPaymentGateway.Shared.Infrastructure.Services;

/// <summary>
/// Composite current user service that automatically switches between HTTP and system context
/// Uses HTTP context when available, falls back to system context for background operations
/// </summary>
public class CompositeCurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly HttpCurrentUserService _httpUserService;
    private readonly SystemCurrentUserService _systemUserService;

    public CompositeCurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        _httpUserService = new HttpCurrentUserService(httpContextAccessor);
        _systemUserService = new SystemCurrentUserService();
    }

    private ICurrentUserService CurrentService => 
        _httpContextAccessor.HttpContext != null ? _httpUserService : _systemUserService;

    public string? UserId => CurrentService.UserId;
    public string? Username => CurrentService.Username;
    public string? DisplayName => CurrentService.DisplayName;
    public string? TenantId => CurrentService.TenantId;
    public bool IsAuthenticated => CurrentService.IsAuthenticated;
    public string? IpAddress => CurrentService.IpAddress;
    public string? UserAgent => CurrentService.UserAgent;

    public bool IsInRole(string role) => CurrentService.IsInRole(role);
    public string? GetClaimValue(string claimType) => CurrentService.GetClaimValue(claimType);
    public IDictionary<string, string> GetAllClaims() => CurrentService.GetAllClaims();
}
