using System.Text.Json;
using ChthonPaymentGateway.Shared.Domain.EventSourcing;

namespace ChthonPaymentGateway.Shared.Domain.Aggregates;

/// <summary>
/// Interface for aggregate root entities
/// </summary>
public interface IAggregateRoot<TId>
{
    TId Id { get; }
    IReadOnlyList<IDomainEvent> DomainEvents { get; }
    void ClearDomainEvents();
}

/// <summary>
/// Base class for all aggregates supporting event sourcing
/// Implements event sourcing patterns with domain event handling
/// </summary>
public abstract class EventSourcedAggregateRoot<TId> : IAggregateRoot<TId>
    where TId : struct
{
    private readonly List<IDomainEvent> _domainEvents = new();
    private readonly List<IDomainEvent> _uncommittedEvents = new();

    protected EventSourcedAggregateRoot(TId id)
    {
        Id = id;
        Version = 0;
    }

    /// <summary>
    /// Aggregate identifier
    /// </summary>
    public TId Id { get; protected set; }

    /// <summary>
    /// Current version of the aggregate (number of events applied)
    /// Used for optimistic concurrency control
    /// </summary>
    public long Version { get; protected set; }

    /// <summary>
    /// All domain events (committed and uncommitted)
    /// </summary>
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// Uncommitted events that need to be persisted
    /// </summary>
    public IReadOnlyList<IDomainEvent> UncommittedEvents => _uncommittedEvents.AsReadOnly();

    /// <summary>
    /// Indicates if the aggregate has uncommitted changes
    /// </summary>
    public bool HasUncommittedEvents => _uncommittedEvents.Any();

    /// <summary>
    /// Add a new domain event
    /// The event will be applied to the aggregate and marked as uncommitted
    /// </summary>
    protected void AddEvent(IDomainEvent domainEvent)
    {
        // Create a new domain event with updated metadata
        // Note: In a real implementation, you might want to use a builder pattern
        // or a more sophisticated approach for event creation
        
        _domainEvents.Add(domainEvent);
        _uncommittedEvents.Add(domainEvent);
        
        // Apply the event to update aggregate state
        ApplyEvent(domainEvent);
        
        Version++;
    }

    /// <summary>
    /// Apply an event to the aggregate state
    /// This method should be overridden to handle specific event types
    /// </summary>
    protected abstract void ApplyEvent(IDomainEvent domainEvent);

    /// <summary>
    /// Load aggregate from historical events
    /// Used for aggregate reconstruction from event store
    /// </summary>
    public void LoadFromHistory(IEnumerable<IDomainEvent> events)
    {
        foreach (var domainEvent in events.OrderBy(e => e.AggregateVersion))
        {
            ApplyEvent(domainEvent);
            _domainEvents.Add(domainEvent);
            Version = Math.Max(Version, domainEvent.AggregateVersion);
        }
    }

    /// <summary>
    /// Mark all uncommitted events as committed
    /// Called after successful persistence to event store
    /// </summary>
    public void MarkEventsAsCommitted()
    {
        _uncommittedEvents.Clear();
    }

    /// <summary>
    /// Clear all domain events
    /// </summary>
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
        _uncommittedEvents.Clear();
    }

    /// <summary>
    /// Create a snapshot of the current aggregate state
    /// Used for performance optimization to avoid replaying all events
    /// </summary>
    public virtual object CreateSnapshot()
    {
        // Default implementation using JSON serialization
        // Can be overridden for custom snapshot logic
        return JsonSerializer.Serialize(this, GetType(), new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
    }

    /// <summary>
    /// Apply a snapshot to restore aggregate state
    /// Used when loading aggregate with snapshot optimization
    /// </summary>
    public virtual void ApplySnapshot(object snapshot, long snapshotVersion)
    {
        if (snapshot is string jsonSnapshot)
        {
            var restoredAggregate = JsonSerializer.Deserialize(jsonSnapshot, GetType(), new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            if (restoredAggregate != null)
            {
                // Copy state from deserialized object
                // This is a simplified approach - in production, consider more robust state copying
                var properties = GetType().GetProperties()
                    .Where(p => p.CanWrite && p.Name != nameof(Version) && p.Name != nameof(Id));

                foreach (var property in properties)
                {
                    var value = property.GetValue(restoredAggregate);
                    property.SetValue(this, value);
                }

                Version = snapshotVersion;
            }
        }
    }

    /// <summary>
    /// Validate aggregate invariants
    /// Should be called before persisting events
    /// </summary>
    public virtual void ValidateInvariants()
    {
        // Default implementation - override in derived classes
        // Throw exception if invariants are violated
    }

    /// <summary>
    /// Get aggregate type name for event store
    /// </summary>
    public virtual string GetAggregateType()
    {
        return GetType().Name.Replace("Aggregate", "");
    }
}

/// <summary>
/// Repository interface for event-sourced aggregates
/// Provides methods for loading and saving aggregates using event sourcing
/// </summary>
public interface IEventSourcedRepository<TAggregate, TId>
    where TAggregate : EventSourcedAggregateRoot<TId>
    where TId : struct
{
    /// <summary>
    /// Load aggregate by ID from event store
    /// Reconstructs aggregate state by replaying events
    /// </summary>
    Task<TAggregate?> GetByIdAsync(TId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Save aggregate to event store
    /// Persists uncommitted events and updates aggregate version
    /// </summary>
    Task SaveAsync(TAggregate aggregate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if aggregate exists
    /// </summary>
    Task<bool> ExistsAsync(TId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Load aggregate with snapshot optimization
    /// Uses snapshot if available, then applies subsequent events
    /// </summary>
    Task<TAggregate?> GetByIdWithSnapshotAsync(TId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Create snapshot for aggregate
    /// Saves current state for performance optimization
    /// </summary>
    Task CreateSnapshotAsync(TAggregate aggregate, CancellationToken cancellationToken = default);
}

/// <summary>
/// Event serializer interface - simplified for compilation
/// </summary>
public interface IEventSerializer
{
    string Serialize(IDomainEvent domainEvent);
    IDomainEvent Deserialize(string eventData, string eventType);
}

/// <summary>
/// Logger interface - simplified for compilation
/// </summary>
public interface ILogger
{
    void LogDebug(string message, params object[] args);
    void LogInformation(string message, params object[] args);
    void LogError(Exception exception, string message, params object[] args);
}

/// <summary>
/// Base repository implementation for event-sourced aggregates
/// </summary>
public abstract class EventSourcedRepositoryBase<TAggregate, TId> : IEventSourcedRepository<TAggregate, TId>
    where TAggregate : EventSourcedAggregateRoot<TId>
    where TId : struct
{
    protected readonly IEventStore _eventStore;
    protected readonly IEventSerializer _eventSerializer;
    protected readonly ILogger _logger;

    protected EventSourcedRepositoryBase(
        IEventStore eventStore,
        IEventSerializer eventSerializer,
        ILogger logger)
    {
        _eventStore = eventStore;
        _eventSerializer = eventSerializer;
        _logger = logger;
    }

    /// <summary>
    /// Load aggregate from event store
    /// </summary>
    public async Task<TAggregate?> GetByIdAsync(TId id, CancellationToken cancellationToken = default)
    {
        var aggregateId = id.ToString()!;
        var aggregateType = GetAggregateType();

        var exists = await _eventStore.AggregateExistsAsync(aggregateId, aggregateType, cancellationToken);
        if (!exists)
        {
            return null;
        }

        var storedEvents = await _eventStore.GetEventsAsync(aggregateId, aggregateType, cancellationToken: cancellationToken);
        var domainEvents = storedEvents.Select(se => _eventSerializer.Deserialize(se.EventData, se.EventType)).ToList();

        var aggregate = CreateAggregate(id);
        aggregate.LoadFromHistory(domainEvents);

        _logger.LogDebug(
            "Loaded aggregate {AggregateType}:{AggregateId} with {EventCount} events, version {Version}",
            aggregateType, aggregateId, storedEvents.Count(), aggregate.Version);

        return aggregate;
    }

    /// <summary>
    /// Save aggregate to event store
    /// </summary>
    public async Task SaveAsync(TAggregate aggregate, CancellationToken cancellationToken = default)
    {
        if (!aggregate.HasUncommittedEvents)
        {
            return;
        }

        var aggregateId = aggregate.Id.ToString()!;
        var aggregateType = GetAggregateType();
        var expectedVersion = aggregate.Version - aggregate.UncommittedEvents.Count;

        // Validate aggregate invariants before saving
        aggregate.ValidateInvariants();

        await _eventStore.SaveEventsAsync(
            aggregateId,
            aggregateType,
            aggregate.UncommittedEvents,
            expectedVersion,
            cancellationToken);

        // Mark events as committed
        aggregate.MarkEventsAsCommitted();

        _logger.LogInformation(
            "Saved aggregate {AggregateType}:{AggregateId} with {EventCount} new events, version {Version}",
            aggregateType, aggregateId, aggregate.UncommittedEvents.Count, aggregate.Version);
    }

    /// <summary>
    /// Check if aggregate exists
    /// </summary>
    public async Task<bool> ExistsAsync(TId id, CancellationToken cancellationToken = default)
    {
        var aggregateId = id.ToString()!;
        var aggregateType = GetAggregateType();

        return await _eventStore.AggregateExistsAsync(aggregateId, aggregateType, cancellationToken);
    }

    /// <summary>
    /// Load aggregate with snapshot optimization
    /// </summary>
    public async Task<TAggregate?> GetByIdWithSnapshotAsync(TId id, CancellationToken cancellationToken = default)
    {
        var aggregateId = id.ToString()!;
        var aggregateType = GetAggregateType();

        var exists = await _eventStore.AggregateExistsAsync(aggregateId, aggregateType, cancellationToken);
        if (!exists)
        {
            return null;
        }

        // Try to load from snapshot first
        var snapshot = await _eventStore.GetSnapshotAsync<object>(aggregateId, aggregateType, cancellationToken);
        
        var aggregate = CreateAggregate(id);
        long fromVersion = 0;

        if (snapshot != null)
        {
            aggregate.ApplySnapshot(snapshot.Data, snapshot.Version);
            fromVersion = snapshot.Version;
        }

        // Load events after snapshot
        var storedEvents = await _eventStore.GetEventsAsync(aggregateId, aggregateType, fromVersion, cancellationToken);
        var domainEvents = storedEvents.Select(se => _eventSerializer.Deserialize(se.EventData, se.EventType));

        var eventsList = domainEvents.ToList();
        if (eventsList.Any())
        {
            aggregate.LoadFromHistory(eventsList);
        }

        return aggregate;
    }

    /// <summary>
    /// Create snapshot for performance optimization
    /// </summary>
    public async Task CreateSnapshotAsync(TAggregate aggregate, CancellationToken cancellationToken = default)
    {
        var aggregateId = aggregate.Id.ToString()!;
        var aggregateType = GetAggregateType();
        var snapshot = aggregate.CreateSnapshot();

        await _eventStore.SaveSnapshotAsync(aggregateId, aggregateType, aggregate.Version, snapshot, cancellationToken);

        _logger.LogInformation(
            "Created snapshot for aggregate {AggregateType}:{AggregateId} at version {Version}",
            aggregateType, aggregateId, aggregate.Version);
    }

    /// <summary>
    /// Create new aggregate instance
    /// Must be implemented by concrete repositories
    /// </summary>
    protected abstract TAggregate CreateAggregate(TId id);

    /// <summary>
    /// Get aggregate type name
    /// </summary>
    protected virtual string GetAggregateType()
    {
        return typeof(TAggregate).Name.Replace("Aggregate", "");
    }
}
