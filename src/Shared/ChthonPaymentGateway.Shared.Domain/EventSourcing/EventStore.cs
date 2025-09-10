using ChthonPaymentGateway.Shared.Domain.Events;

namespace ChthonPaymentGateway.Shared.Domain.EventSourcing;

/// <summary>
/// Base interface for all domain events that can be stored in event store
/// Provides event versioning and metadata for event sourcing
/// </summary>
public interface IDomainEvent
{
    /// <summary>
    /// Unique identifier for the event
    /// </summary>
    Guid EventId { get; }
    
    /// <summary>
    /// Identifier of the aggregate that raised the event
    /// </summary>
    string AggregateId { get; }
    
    /// <summary>
    /// Type of the aggregate that raised the event
    /// </summary>
    string AggregateType { get; }
    
    /// <summary>
    /// Version of the aggregate when this event was raised
    /// Used for optimistic concurrency control
    /// </summary>
    long AggregateVersion { get; }
    
    /// <summary>
    /// Timestamp when the event occurred
    /// </summary>
    DateTime OccurredOn { get; }
    
    /// <summary>
    /// Type of the event for serialization purposes
    /// </summary>
    string EventType { get; }
    
    /// <summary>
    /// Event version for schema evolution
    /// </summary>
    int EventVersion { get; }
    
    /// <summary>
    /// User who initiated the action that caused this event
    /// </summary>
    string? UserId { get; }
    
    /// <summary>
    /// Correlation ID for tracing requests across services
    /// </summary>
    string? CorrelationId { get; }
    
    /// <summary>
    /// Additional metadata for the event
    /// </summary>
    Dictionary<string, object>? Metadata { get; }
}

/// <summary>
/// Base implementation of domain event with common properties
/// </summary>
public abstract class DomainEventBase : IDomainEvent
{
    protected DomainEventBase(string aggregateId, string aggregateType, long aggregateVersion)
    {
        EventId = Guid.NewGuid();
        AggregateId = aggregateId;
        AggregateType = aggregateType;
        AggregateVersion = aggregateVersion;
        OccurredOn = DateTime.UtcNow;
        EventType = GetType().Name;
        EventVersion = 1;
        Metadata = new Dictionary<string, object>();
    }

    public Guid EventId { get; }
    public string AggregateId { get; }
    public string AggregateType { get; }
    public long AggregateVersion { get; }
    public DateTime OccurredOn { get; }
    public string EventType { get; }
    public virtual int EventVersion { get; } = 1;
    public string? UserId { get; set; }
    public string? CorrelationId { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
}

/// <summary>
/// Represents a stored event in the event store
/// Contains the serialized event data and metadata
/// </summary>
public class StoredEvent
{
    public StoredEvent(
        IDomainEvent domainEvent, 
        string eventData, 
        string? metadataJson = null)
    {
        EventId = domainEvent.EventId;
        AggregateId = domainEvent.AggregateId;
        AggregateType = domainEvent.AggregateType;
        AggregateVersion = domainEvent.AggregateVersion;
        EventType = domainEvent.EventType;
        EventVersion = domainEvent.EventVersion;
        EventData = eventData;
        MetadataJson = metadataJson;
        OccurredOn = domainEvent.OccurredOn;
        UserId = domainEvent.UserId;
        CorrelationId = domainEvent.CorrelationId;
        CreatedAt = DateTime.UtcNow;
    }

    // Required for EF Core
    private StoredEvent() { }

    public Guid EventId { get; private set; }
    public string AggregateId { get; private set; } = string.Empty;
    public string AggregateType { get; private set; } = string.Empty;
    public long AggregateVersion { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public int EventVersion { get; private set; }
    public string EventData { get; private set; } = string.Empty;
    public string? MetadataJson { get; private set; }
    public DateTime OccurredOn { get; private set; }
    public string? UserId { get; private set; }
    public string? CorrelationId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    
    /// <summary>
    /// Global sequence number for ordering events across all aggregates
    /// </summary>
    public long GlobalSequenceNumber { get; set; }
}

/// <summary>
/// Event store interface for persisting and retrieving domain events
/// Provides the foundation for event sourcing patterns
/// </summary>
public interface IEventStore
{
    /// <summary>
    /// Save events for an aggregate
    /// Ensures atomic persistence with optimistic concurrency control
    /// </summary>
    Task SaveEventsAsync(
        string aggregateId, 
        string aggregateType, 
        IEnumerable<IDomainEvent> events, 
        long expectedVersion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all events for a specific aggregate
    /// Used for aggregate reconstruction from events
    /// </summary>
    Task<IEnumerable<StoredEvent>> GetEventsAsync(
        string aggregateId,
        string aggregateType,
        long fromVersion = 0,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get events across all aggregates from a specific sequence number
    /// Used for event replay and projections
    /// </summary>
    Task<IEnumerable<StoredEvent>> GetEventsFromSequenceAsync(
        long fromSequence,
        int maxCount = 1000,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get events by type for specific time range
    /// Used for analytics and reporting
    /// </summary>
    Task<IEnumerable<StoredEvent>> GetEventsByTypeAsync(
        string eventType,
        DateTime? from = null,
        DateTime? to = null,
        int maxCount = 1000,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get events by correlation ID for tracing
    /// </summary>
    Task<IEnumerable<StoredEvent>> GetEventsByCorrelationIdAsync(
        string correlationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get the current version of an aggregate
    /// </summary>
    Task<long> GetAggregateVersionAsync(
        string aggregateId,
        string aggregateType,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if an aggregate exists in the event store
    /// </summary>
    Task<bool> AggregateExistsAsync(
        string aggregateId,
        string aggregateType,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Create a snapshot of an aggregate at a specific version
    /// Used for performance optimization
    /// </summary>
    Task SaveSnapshotAsync<T>(
        string aggregateId,
        string aggregateType,
        long version,
        T snapshot,
        CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Get the latest snapshot of an aggregate
    /// </summary>
    Task<AggregateSnapshot<T>?> GetSnapshotAsync<T>(
        string aggregateId,
        string aggregateType,
        CancellationToken cancellationToken = default) where T : class;
}

/// <summary>
/// Aggregate snapshot for performance optimization
/// Stores the state of an aggregate at a specific version
/// </summary>
public class AggregateSnapshot<T> where T : class
{
    public AggregateSnapshot(
        string aggregateId,
        string aggregateType,
        long version,
        T data)
    {
        AggregateId = aggregateId;
        AggregateType = aggregateType;
        Version = version;
        Data = data;
        CreatedAt = DateTime.UtcNow;
    }

    public string AggregateId { get; }
    public string AggregateType { get; }
    public long Version { get; }
    public T Data { get; }
    public DateTime CreatedAt { get; }
}

/// <summary>
/// Event store repository for managing aggregate snapshots
/// </summary>
public class EventStoreSnapshot
{
    public string AggregateId { get; set; } = string.Empty;
    public string AggregateType { get; set; } = string.Empty;
    public long Version { get; set; }
    public string SnapshotData { get; set; } = string.Empty;
    public string SnapshotType { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Exception thrown when there's a concurrency conflict in event store
/// </summary>
public class ConcurrencyException : Exception
{
    public string AggregateId { get; }
    public string AggregateType { get; }
    public long ExpectedVersion { get; }
    public long ActualVersion { get; }

    public ConcurrencyException(
        string aggregateId,
        string aggregateType,
        long expectedVersion,
        long actualVersion)
        : base($"Concurrency conflict for {aggregateType} with ID {aggregateId}. Expected version {expectedVersion}, but actual version is {actualVersion}")
    {
        AggregateId = aggregateId;
        AggregateType = aggregateType;
        ExpectedVersion = expectedVersion;
        ActualVersion = actualVersion;
    }
}

/// <summary>
/// Exception thrown when an aggregate is not found in event store
/// </summary>
public class AggregateNotFoundException : Exception
{
    public string AggregateId { get; }
    public string AggregateType { get; }

    public AggregateNotFoundException(string aggregateId, string aggregateType)
        : base($"Aggregate {aggregateType} with ID {aggregateId} not found")
    {
        AggregateId = aggregateId;
        AggregateType = aggregateType;
    }
}
