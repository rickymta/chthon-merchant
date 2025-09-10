using System.Text.Json;
using System.Text.RegularExpressions;

namespace ChthonPaymentGateway.Shared.Application.Services;

/// <summary>
/// Service for sanitizing sensitive data in logs and responses
/// Removes or masks sensitive information like credit cards, passwords, tokens, etc.
/// </summary>
public interface IDataSanitizationService
{
    /// <summary>
    /// Sanitizes an object by removing or masking sensitive properties
    /// </summary>
    object SanitizeObject(object? obj);

    /// <summary>
    /// Sanitizes a JSON string by removing or masking sensitive fields
    /// </summary>
    string SanitizeJson(string json);

    /// <summary>
    /// Checks if a property name indicates sensitive data
    /// </summary>
    bool IsSensitiveProperty(string propertyName);
}

/// <summary>
/// Default implementation of data sanitization service
/// Uses pattern matching to identify and mask sensitive data
/// </summary>
public class DataSanitizationService : IDataSanitizationService
{
    private static readonly string[] SensitiveProperties = {
        // Authentication & Security
        "password", "passwd", "pwd", "secret", "key", "token", "auth", "authorization",
        "bearer", "jwt", "apikey", "api_key", "clientsecret", "client_secret",
        
        // Payment Information
        "cardnumber", "card_number", "ccnumber", "cc_number", "pan", "primaryaccountnumber",
        "cvv", "cvc", "csc", "securitycode", "security_code", "verificationvalue",
        "expiry", "expirydate", "expiry_date", "expirationdate", "expiration_date",
        "pin", "sortcode", "sort_code", "routingnumber", "routing_number", "iban",
        
        // Personal Information
        "ssn", "socialsecurity", "social_security_number", "taxid", "tax_id",
        "passport", "driverlicense", "driver_license", "nationalid", "national_id",
        
        // Banking Information
        "accountnumber", "account_number", "bankaccount", "bank_account",
        "swiftcode", "swift_code", "bic", "sortcode", "sort_code"
    };

    private static readonly Regex[] SensitivePatterns = {
        // Credit card patterns
        new Regex(@"\b\d{4}[\s\-]?\d{4}[\s\-]?\d{4}[\s\-]?\d{4}\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
        new Regex(@"\b\d{4}[\s\-]?\d{6}[\s\-]?\d{5}\b", RegexOptions.Compiled | RegexOptions.IgnoreCase), // Amex
        
        // Email patterns (partial masking)
        new Regex(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b", RegexOptions.Compiled),
        
        // Phone patterns
        new Regex(@"\+?[\d\s\-\(\)]{10,}", RegexOptions.Compiled),
        
        // Token patterns (long alphanumeric strings)
        new Regex(@"\b[A-Za-z0-9]{32,}\b", RegexOptions.Compiled),
        
        // JWT tokens
        new Regex(@"eyJ[A-Za-z0-9\-_=]+\.[A-Za-z0-9\-_=]+\.?[A-Za-z0-9\-_.+/=]*", RegexOptions.Compiled)
    };

    public object SanitizeObject(object? obj)
    {
        if (obj == null) return "null";

        try
        {
            var json = JsonSerializer.Serialize(obj, new JsonSerializerOptions 
            { 
                WriteIndented = false,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            
            var sanitizedJson = SanitizeJson(json);
            return JsonSerializer.Deserialize<object>(sanitizedJson) ?? "{}";
        }
        catch
        {
            // If serialization fails, return a safe representation
            return $"[{obj.GetType().Name}]";
        }
    }

    public string SanitizeJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return json;

        try
        {
            using var document = JsonDocument.Parse(json);
            var sanitized = SanitizeJsonElement(document.RootElement);
            return JsonSerializer.Serialize(sanitized, new JsonSerializerOptions 
            { 
                WriteIndented = false 
            });
        }
        catch
        {
            // If JSON parsing fails, apply string-based sanitization
            return SanitizeString(json);
        }
    }

    public bool IsSensitiveProperty(string propertyName)
    {
        if (string.IsNullOrWhiteSpace(propertyName))
            return false;

        var lowerName = propertyName.ToLowerInvariant();
        return SensitiveProperties.Any(sensitive => lowerName.Contains(sensitive));
    }

    private object SanitizeJsonElement(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Object => SanitizeJsonObject(element),
            JsonValueKind.Array => SanitizeJsonArray(element),
            JsonValueKind.String => SanitizeString(element.GetString() ?? ""),
            JsonValueKind.Number => element.GetRawText(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            _ => element.GetRawText()
        };
    }

    private Dictionary<string, object?> SanitizeJsonObject(JsonElement element)
    {
        var result = new Dictionary<string, object?>();

        foreach (var property in element.EnumerateObject())
        {
            var key = property.Name;
            var value = property.Value;

            if (IsSensitiveProperty(key))
            {
                result[key] = MaskSensitiveValue(value);
            }
            else
            {
                result[key] = SanitizeJsonElement(value);
            }
        }

        return result;
    }

    private object[] SanitizeJsonArray(JsonElement element)
    {
        return element.EnumerateArray()
            .Select(SanitizeJsonElement)
            .ToArray();
    }

    private string MaskSensitiveValue(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.String)
        {
            var stringValue = value.GetString() ?? "";
            return MaskString(stringValue);
        }
        
        return "***MASKED***";
    }

    private string MaskString(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return input;

        // Mask credit card numbers
        if (input.Length >= 13 && input.Length <= 19 && input.All(c => char.IsDigit(c) || c == ' ' || c == '-'))
        {
            return MaskCreditCard(input);
        }

        // Mask emails
        if (input.Contains('@') && input.Contains('.'))
        {
            return MaskEmail(input);
        }

        // Mask long tokens/keys
        if (input.Length > 20 && input.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'))
        {
            return $"{input[..4]}***{input[^4..]}";
        }

        // Default masking for short sensitive values
        return input.Length <= 4 ? "***" : $"{input[0]}***{input[^1]}";
    }

    private string SanitizeString(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return input;

        var result = input;

        // Apply regex patterns to mask sensitive data
        foreach (var pattern in SensitivePatterns)
        {
            result = pattern.Replace(result, match => MaskMatch(match.Value));
        }

        return result;
    }

    private string MaskMatch(string match)
    {
        if (match.Length <= 4)
            return "***";

        if (match.Contains('@')) // Email
            return MaskEmail(match);

        if (match.All(c => char.IsDigit(c) || c == ' ' || c == '-')) // Credit card
            return MaskCreditCard(match);

        // Generic masking
        return $"{match[..2]}***{match[^2..]}";
    }

    private string MaskEmail(string email)
    {
        var parts = email.Split('@');
        if (parts.Length != 2) return "***@***.***";

        var username = parts[0];
        var domain = parts[1];

        var maskedUsername = username.Length <= 2 ? "***" : $"{username[0]}***{username[^1]}";
        var maskedDomain = domain.Length <= 4 ? "***.***" : $"{domain[..2]}***{domain[^2..]}";

        return $"{maskedUsername}@{maskedDomain}";
    }

    private string MaskCreditCard(string cardNumber)
    {
        var digitsOnly = new string(cardNumber.Where(char.IsDigit).ToArray());
        if (digitsOnly.Length < 4) return "***";

        return $"****-****-****-{digitsOnly[^4..]}";
    }
}
