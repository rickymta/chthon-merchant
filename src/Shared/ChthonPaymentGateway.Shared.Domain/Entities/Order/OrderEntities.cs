using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.ValueObjects;

namespace ChthonPaymentGateway.Shared.Domain.Entities.Order;

/// <summary>
/// Payment Session entity - links orders to checkout sessions
/// </summary>
public class PaymentSession : Entity<PaymentSessionId>
{
    public OrderId OrderId { get; private set; } = null!;
    public SessionState State { get; private set; }
    public Money Amount { get; private set; } = null!;
    public Currency Currency { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? PaymentMethodSelected { get; private set; }
    public string? FailureReason { get; private set; }
    public int AttemptCount { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = new();

    private PaymentSession() : base() { } // EF Constructor

    public PaymentSession(
        PaymentSessionId id,
        OrderId orderId,
        Money amount,
        TimeSpan? sessionTimeout = null) : base(id)
    {
        OrderId = orderId ?? throw new ArgumentNullException(nameof(orderId));
        Amount = amount ?? throw new ArgumentNullException(nameof(amount));
        Currency = amount.Currency;
        State = SessionState.Created;
        CreatedAt = DateTime.UtcNow;
        ExpiresAt = DateTime.UtcNow.Add(sessionTimeout ?? TimeSpan.FromMinutes(30));
        AttemptCount = 0;
    }

    public void StartCheckout(string paymentMethod)
    {
        if (State != SessionState.Created)
            throw new InvalidOperationException($"Cannot start checkout for session in {State} state");

        if (IsExpired())
            throw new InvalidOperationException("Payment session has expired");

        State = SessionState.CheckoutStarted;
        PaymentMethodSelected = paymentMethod;
        AttemptCount++;
    }

    public void CompletePayment()
    {
        if (State != SessionState.CheckoutStarted)
            throw new InvalidOperationException($"Cannot complete payment for session in {State} state");

        State = SessionState.PaymentCompleted;
        CompletedAt = DateTime.UtcNow;
    }

    public void Fail(string reason)
    {
        State = SessionState.Failed;
        FailureReason = reason;
    }

    public void Expire()
    {
        if (State == SessionState.Created || State == SessionState.CheckoutStarted)
        {
            State = SessionState.Expired;
        }
    }

    public bool IsExpired()
    {
        return DateTime.UtcNow > ExpiresAt;
    }

    public void AddMetadata(string key, string value)
    {
        Metadata[key] = value;
    }
}

/// <summary>
/// Payment Session ID value object
/// </summary>
public sealed class PaymentSessionId : ValueObject
{
    public string Value { get; }

    public PaymentSessionId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Payment session ID cannot be empty", nameof(value));

        Value = value;
    }

    public static PaymentSessionId NewId() => new($"ps_{Guid.NewGuid():N}");

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    public static implicit operator string(PaymentSessionId sessionId) => sessionId.Value;
    public static explicit operator PaymentSessionId(string value) => new(value);
}

/// <summary>
/// Session state enumeration
/// </summary>
public enum SessionState
{
    Created = 0,
    CheckoutStarted = 1,
    PaymentCompleted = 2,
    Failed = 3,
    Expired = 4
}

/// <summary>
/// Idempotency Key entity for duplicate prevention
/// </summary>
public class IdempotencyKey : Entity<IdempotencyKeyId>
{
    public string Key { get; private set; } = string.Empty;
    public string RequestHash { get; private set; } = string.Empty;
    public string? ResponseData { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public bool IsUsed { get; private set; }

    private IdempotencyKey() : base() { } // EF Constructor

    public IdempotencyKey(
        IdempotencyKeyId id,
        string key,
        string requestHash,
        TimeSpan? ttl = null) : base(id)
    {
        Key = key ?? throw new ArgumentNullException(nameof(key));
        RequestHash = requestHash ?? throw new ArgumentNullException(nameof(requestHash));
        CreatedAt = DateTime.UtcNow;
        ExpiresAt = DateTime.UtcNow.Add(ttl ?? TimeSpan.FromHours(24));
        IsUsed = false;
    }

    public void MarkAsUsed(string responseData)
    {
        IsUsed = true;
        ResponseData = responseData;
    }

    public bool IsExpired()
    {
        return DateTime.UtcNow > ExpiresAt;
    }

    public bool IsValidForRequest(string requestHash)
    {
        return !IsExpired() && RequestHash == requestHash;
    }
}

/// <summary>
/// Idempotency Key ID value object
/// </summary>
public sealed class IdempotencyKeyId : ValueObject
{
    public string Value { get; }

    public IdempotencyKeyId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Idempotency key ID cannot be empty", nameof(value));

        Value = value;
    }

    public static IdempotencyKeyId NewId() => new($"ik_{Guid.NewGuid():N}");

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
