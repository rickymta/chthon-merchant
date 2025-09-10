namespace ChthonPaymentGateway.Shared.Domain.Services;

/// <summary>
/// Simple interface for getting current user context
/// Used by infrastructure components for audit field population
/// </summary>
public interface IUserContextProvider
{
    /// <summary>
    /// Gets the current user identifier
    /// Returns "anonymous" if no user is available
    /// </summary>
    string GetCurrentUserId();

    /// <summary>
    /// Gets additional user context for audit purposes
    /// </summary>
    string? GetCurrentUsername();
}
