using ChthonPaymentGateway.Shared.Domain.Common;

namespace ChthonPaymentGateway.Shared.Domain.ValueObjects;

/// <summary>
/// Money value object representing monetary amounts
/// </summary>
public sealed class Money : ValueObject
{
    public decimal Amount { get; }
    public Currency Currency { get; }

    public Money(decimal amount, Currency currency)
    {
        if (amount < 0)
            throw new ArgumentException("Amount cannot be negative", nameof(amount));
        
        Amount = Math.Round(amount, currency.DecimalPlaces);
        Currency = currency ?? throw new ArgumentNullException(nameof(currency));
    }

    public static Money Zero(Currency currency) => new(0, currency);

    public Money Add(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot add money with different currencies: {Currency.Code} and {other.Currency.Code}");

        return new Money(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot subtract money with different currencies: {Currency.Code} and {other.Currency.Code}");

        var result = Amount - other.Amount;
        if (result < 0)
            throw new InvalidOperationException("Subtraction would result in negative amount");

        return new Money(result, Currency);
    }

    public Money Multiply(decimal factor)
    {
        if (factor < 0)
            throw new ArgumentException("Factor cannot be negative", nameof(factor));

        return new Money(Amount * factor, Currency);
    }

    public Money Divide(decimal divisor)
    {
        if (divisor <= 0)
            throw new ArgumentException("Divisor must be positive", nameof(divisor));

        return new Money(Amount / divisor, Currency);
    }

    public bool IsGreaterThan(Money other)
    {
        EnsureSameCurrency(other);
        return Amount > other.Amount;
    }

    public bool IsLessThan(Money other)
    {
        EnsureSameCurrency(other);
        return Amount < other.Amount;
    }

    private void EnsureSameCurrency(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot compare money with different currencies: {Currency.Code} and {other.Currency.Code}");
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }

    public override string ToString()
    {
        return $"{Amount.ToString($"F{Currency.DecimalPlaces}")} {Currency.Code}";
    }

    public static bool operator >(Money left, Money right) => left.IsGreaterThan(right);
    public static bool operator <(Money left, Money right) => left.IsLessThan(right);
    public static bool operator >=(Money left, Money right) => left.IsGreaterThan(right) || left.Equals(right);
    public static bool operator <=(Money left, Money right) => left.IsLessThan(right) || left.Equals(right);
    public static Money operator +(Money left, Money right) => left.Add(right);
    public static Money operator -(Money left, Money right) => left.Subtract(right);
    public static Money operator *(Money money, decimal factor) => money.Multiply(factor);
    public static Money operator /(Money money, decimal divisor) => money.Divide(divisor);
}

/// <summary>
/// Currency value object
/// </summary>
public sealed class Currency : ValueObject
{
    public string Code { get; }
    public string Name { get; }
    public int DecimalPlaces { get; }

    public Currency(string code, string name, int decimalPlaces = 2)
    {
        Code = code?.ToUpperInvariant() ?? throw new ArgumentNullException(nameof(code));
        Name = name ?? throw new ArgumentNullException(nameof(name));
        DecimalPlaces = decimalPlaces;

        if (string.IsNullOrWhiteSpace(code) || code.Length != 3)
            throw new ArgumentException("Currency code must be 3 characters", nameof(code));
        
        if (decimalPlaces < 0 || decimalPlaces > 4)
            throw new ArgumentException("Decimal places must be between 0 and 4", nameof(decimalPlaces));
    }

    // Common currencies
    public static readonly Currency USD = new("USD", "US Dollar", 2);
    public static readonly Currency EUR = new("EUR", "Euro", 2);
    public static readonly Currency GBP = new("GBP", "British Pound", 2);
    public static readonly Currency JPY = new("JPY", "Japanese Yen", 0);
    public static readonly Currency VND = new("VND", "Vietnamese Dong", 0);
    public static readonly Currency SGD = new("SGD", "Singapore Dollar", 2);
    public static readonly Currency THB = new("THB", "Thai Baht", 2);
    public static readonly Currency MYR = new("MYR", "Malaysian Ringgit", 2);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Code;
    }

    public override string ToString() => Code;
}

/// <summary>
/// Email value object
/// </summary>
public sealed class Email : ValueObject
{
    public string Value { get; }

    public Email(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Email cannot be empty", nameof(value));

        if (!IsValidEmail(value))
            throw new ArgumentException("Invalid email format", nameof(value));

        Value = value.ToLowerInvariant();
    }

    private static bool IsValidEmail(string email)
    {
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

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    public static implicit operator string(Email email) => email.Value;
    public static explicit operator Email(string email) => new(email);
}

/// <summary>
/// Phone number value object
/// </summary>
public sealed class PhoneNumber : ValueObject
{
    public string Value { get; }
    public string CountryCode { get; }
    public string Number { get; }

    public PhoneNumber(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Phone number cannot be empty", nameof(value));

        var cleaned = CleanPhoneNumber(value);
        if (!IsValidPhoneNumber(cleaned))
            throw new ArgumentException("Invalid phone number format", nameof(value));

        Value = cleaned;
        (CountryCode, Number) = ParsePhoneNumber(cleaned);
    }

    private static string CleanPhoneNumber(string phone)
    {
        return new string(phone.Where(char.IsDigit).ToArray());
    }

    private static bool IsValidPhoneNumber(string phone)
    {
        return phone.Length >= 7 && phone.Length <= 15;
    }

    private static (string CountryCode, string Number) ParsePhoneNumber(string phone)
    {
        // Simple parsing - in real implementation, use a proper phone number library
        if (phone.Length > 10 && phone.StartsWith("1"))
            return ("1", phone[1..]);
        
        if (phone.Length > 9 && phone.StartsWith("84"))
            return ("84", phone[2..]);

        return ("", phone);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    public static implicit operator string(PhoneNumber phone) => phone.Value;
    public static explicit operator PhoneNumber(string phone) => new(phone);
}

/// <summary>
/// Address value object
/// </summary>
public sealed class Address : ValueObject
{
    public string Line1 { get; }
    public string? Line2 { get; }
    public string City { get; }
    public string State { get; }
    public string PostalCode { get; }
    public string Country { get; }

    public Address(string line1, string? line2, string city, string state, string postalCode, string country)
    {
        Line1 = line1?.Trim() ?? throw new ArgumentNullException(nameof(line1));
        Line2 = line2?.Trim();
        City = city?.Trim() ?? throw new ArgumentNullException(nameof(city));
        State = state?.Trim() ?? throw new ArgumentNullException(nameof(state));
        PostalCode = postalCode?.Trim() ?? throw new ArgumentNullException(nameof(postalCode));
        Country = country?.Trim().ToUpperInvariant() ?? throw new ArgumentNullException(nameof(country));

        if (string.IsNullOrWhiteSpace(Line1))
            throw new ArgumentException("Address line 1 cannot be empty", nameof(line1));

        if (string.IsNullOrWhiteSpace(City))
            throw new ArgumentException("City cannot be empty", nameof(city));

        if (string.IsNullOrWhiteSpace(State))
            throw new ArgumentException("State cannot be empty", nameof(state));

        if (string.IsNullOrWhiteSpace(PostalCode))
            throw new ArgumentException("Postal code cannot be empty", nameof(postalCode));

        if (Country.Length != 2)
            throw new ArgumentException("Country must be 2-letter ISO code", nameof(country));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Line1;
        yield return Line2;
        yield return City;
        yield return State;
        yield return PostalCode;
        yield return Country;
    }

    public override string ToString()
    {
        var address = Line1;
        if (!string.IsNullOrEmpty(Line2))
            address += $", {Line2}";
        address += $", {City}, {State} {PostalCode}, {Country}";
        return address;
    }
}
