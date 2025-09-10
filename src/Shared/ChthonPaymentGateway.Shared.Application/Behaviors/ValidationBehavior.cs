using FluentValidation;
using MediatR;
using ChthonPaymentGateway.Shared.Contracts.CQRS;

namespace ChthonPaymentGateway.Shared.Application.Behaviors;

/// <summary>
/// MediatR Pipeline Behavior for validating requests using FluentValidation
/// </summary>
/// <typeparam name="TRequest">Request type</typeparam>
/// <typeparam name="TResponse">Response type</typeparam>
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (!_validators.Any())
        {
            return await next();
        }

        var context = new ValidationContext<TRequest>(request);

        var validationResults = await Task.WhenAll(
            _validators.Select(validator => validator.ValidateAsync(context, cancellationToken)));

        var failures = validationResults
            .Where(result => !result.IsValid)
            .SelectMany(result => result.Errors)
            .ToList();

        if (failures.Any())
        {
            throw new ValidationException("Validation failed", failures);
        }

        return await next();
    }
}

/// <summary>
/// Custom validation exception with structured error information
/// </summary>
public class ValidationException : Exception
{
    public IReadOnlyList<ValidationError> Errors { get; }

    public ValidationException(string message, IEnumerable<FluentValidation.Results.ValidationFailure> failures)
        : base(message)
    {
        Errors = failures
            .Select(failure => new ValidationError(failure.PropertyName, failure.ErrorMessage, failure.AttemptedValue))
            .ToList();
    }

    public ValidationException(string message, IReadOnlyList<ValidationError> errors)
        : base(message)
    {
        Errors = errors;
    }
}

/// <summary>
/// Structured validation error information
/// </summary>
/// <param name="PropertyName">Name of the property that failed validation</param>
/// <param name="ErrorMessage">Validation error message</param>
/// <param name="AttemptedValue">Value that failed validation</param>
public record ValidationError(string PropertyName, string ErrorMessage, object? AttemptedValue);

/// <summary>
/// Base validator class with common validation rules for financial data
/// </summary>
/// <typeparam name="T">Type to validate</typeparam>
public abstract class BaseValidator<T> : AbstractValidator<T>
{
    /// <summary>
    /// Validates that an amount is positive and has appropriate decimal precision for financial calculations
    /// </summary>
    /// <param name="amount">Amount to validate</param>
    /// <returns>True if valid, false otherwise</returns>
    protected bool BeValidAmount(decimal amount)
    {
        return amount > 0 && decimal.Round(amount, 4) == amount;
    }

    /// <summary>
    /// Validates that a currency code is valid ISO 4217 format
    /// </summary>
    /// <param name="currency">Currency code to validate</param>
    /// <returns>True if valid, false otherwise</returns>
    protected bool BeValidCurrency(string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
            return false;

        // List of common supported currencies - extend as needed
        var supportedCurrencies = new[]
        {
            "USD", "EUR", "GBP", "JPY", "CAD", "AUD", "CHF", "CNY", "SEK", "NZD",
            "SGD", "HKD", "NOK", "DKK", "PLN", "CZK", "HUF", "RON", "BGN", "HRK",
            "VND", "THB", "MYR", "IDR", "PHP", "KRW", "INR", "BRL", "MXN", "CLP"
        };

        return supportedCurrencies.Contains(currency.ToUpper());
    }

    /// <summary>
    /// Validates that an email address is valid
    /// </summary>
    /// <param name="email">Email to validate</param>
    /// <returns>True if valid, false otherwise</returns>
    protected bool BeValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Validates that a phone number is valid (basic validation)
    /// </summary>
    /// <param name="phoneNumber">Phone number to validate</param>
    /// <returns>True if valid, false otherwise</returns>
    protected bool BeValidPhoneNumber(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            return false;

        // Remove common phone number separators
        var cleaned = phoneNumber.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "");

        // Check if it contains only digits and is reasonable length
        return cleaned.All(char.IsDigit) && cleaned.Length >= 7 && cleaned.Length <= 15;
    }

    /// <summary>
    /// Validates that a merchant ID follows the expected format
    /// </summary>
    /// <param name="merchantId">Merchant ID to validate</param>
    /// <returns>True if valid, false otherwise</returns>
    protected bool BeValidMerchantId(string merchantId)
    {
        if (string.IsNullOrWhiteSpace(merchantId))
            return false;

        // Merchant ID should be alphanumeric and reasonable length
        return merchantId.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '-') && 
               merchantId.Length >= 3 && 
               merchantId.Length <= 50;
    }

    /// <summary>
    /// Validates that a transaction ID follows the expected format
    /// </summary>
    /// <param name="transactionId">Transaction ID to validate</param>
    /// <returns>True if valid, false otherwise</returns>
    protected bool BeValidTransactionId(string transactionId)
    {
        if (string.IsNullOrWhiteSpace(transactionId))
            return false;

        // Transaction ID should be alphanumeric and reasonable length
        return transactionId.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '-') && 
               transactionId.Length >= 5 && 
               transactionId.Length <= 100;
    }
}
