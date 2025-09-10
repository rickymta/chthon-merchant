using ChthonPaymentGateway.Shared.Application.Services;
using ChthonPaymentGateway.Shared.Domain.Services;

namespace ChthonPaymentGateway.Shared.Infrastructure.Services;

/// <summary>
/// Adapter that bridges ICurrentUserService to IUserContextProvider
/// Allows domain layer to access user context without depending on application layer
/// </summary>
public class UserContextAdapter : IUserContextProvider
{
    private readonly ICurrentUserService _currentUserService;

    public UserContextAdapter(ICurrentUserService currentUserService)
    {
        _currentUserService = currentUserService ?? throw new ArgumentNullException(nameof(currentUserService));
    }

    public string GetCurrentUserId()
    {
        return _currentUserService.UserId ?? "anonymous";
    }

    public string? GetCurrentUsername()
    {
        return _currentUserService.Username ?? _currentUserService.DisplayName;
    }
}
