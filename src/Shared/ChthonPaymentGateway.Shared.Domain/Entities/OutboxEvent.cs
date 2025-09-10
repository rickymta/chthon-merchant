using ChthonPaymentGateway.Shared.Domain.Common;

namespace ChthonPaymentGateway.Shared.Domain.Entities;

// ============================================================================
// OUTBOX EVENT FOR RELIABLE MESSAGING
// ============================================================================
public class OutboxEvent : BaseEntity
{
    public string EventType { get; private set; } = string.Empty;
    public string EventData { get; private set; } = string.Empty;
    public DateTime OccurredOn { get; private set; }
    public DateTime? ProcessedOn { get; private set; }
    public bool IsProcessed { get; private set; }
    public string? Error { get; private set; }
    public int RetryCount { get; private set; }
    public DateTime? NextRetry { get; private set; }

    private OutboxEvent() { } // For EF Core

    public OutboxEvent(
        string eventType,
        string eventData,
        DateTime? occurredOn = null)
    {
        EventType = eventType;
        EventData = eventData;
        OccurredOn = occurredOn ?? DateTime.UtcNow;
        IsProcessed = false;
        RetryCount = 0;
    }

    public void MarkAsProcessed()
    {
        IsProcessed = true;
        ProcessedOn = DateTime.UtcNow;
        Error = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkAsFailed(string error, int maxRetries = 5)
    {
        RetryCount++;
        Error = error;
        
        if (RetryCount >= maxRetries)
        {
            IsProcessed = true; // Stop retrying
        }
        else
        {
            // Exponential backoff: 2^retry minutes
            var delayMinutes = Math.Pow(2, RetryCount);
            NextRetry = DateTime.UtcNow.AddMinutes(delayMinutes);
        }
        
        UpdatedAt = DateTime.UtcNow;
    }

    public bool CanRetry() => !IsProcessed && (NextRetry == null || NextRetry <= DateTime.UtcNow);
}
