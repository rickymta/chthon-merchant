using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using ChthonPaymentGateway.Shared.Domain.EventSourcing;
using ChthonPaymentGateway.Shared.Infrastructure.Persistence;

namespace ChthonPaymentGateway.Shared.Infrastructure.EventSourcing;

/// <summary>
/// Entity Framework Core implementation of event store
/// Provides persistent storage for domain events with optimistic concurrency control
/// </summary>
public class SqlEventStore : IEventStore
{
    private readonly WriteDbContext _context;
    private readonly IEventSerializer _eventSerializer;
    private readonly ILogger<SqlEventStore> _logger;

    public SqlEventStore(
        WriteDbContext context,
        IEventSerializer eventSerializer,
        ILogger<SqlEventStore> logger)
    {
        _context = context;
        _eventSerializer = eventSerializer;
        _logger = logger;
    }

    /// <summary>
    /// Save events for an aggregate with optimistic concurrency control
    /// </summary>
    public async Task SaveEventsAsync(
        string aggregateId,
        string aggregateType,
        IEnumerable<IDomainEvent> events,
        long expectedVersion,
        CancellationToken cancellationToken = default)
    {
        var eventsList = events.ToList();
        if (!eventsList.Any())
        {
            return;
        }

        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        
        try
        {
            // Check current version for concurrency control
            var currentVersion = await GetAggregateVersionAsync(aggregateId, aggregateType, cancellationToken);
            
            if (currentVersion != expectedVersion)
            {
                throw new ConcurrencyException(aggregateId, aggregateType, expectedVersion, currentVersion);
            }

            // Create stored events
            var storedEvents = new List<StoredEvent>();
            var version = expectedVersion;

            foreach (var domainEvent in eventsList)
            {
                version++;
                
                // Update event version
                var eventWithVersion = domainEvent with { AggregateVersion = version };
                
                var eventData = _eventSerializer.Serialize(eventWithVersion);
                var metadataJson = eventWithVersion.Metadata?.Any() == true 
                    ? JsonSerializer.Serialize(eventWithVersion.Metadata) 
                    : null;

                var storedEvent = new StoredEvent(eventWithVersion, eventData, metadataJson);
                storedEvents.Add(storedEvent);
            }

            // Add events to context
            _context.StoredEvents.AddRange(storedEvents);
            
            // Save changes
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Saved {EventCount} events for aggregate {AggregateType}:{AggregateId}, version {Version}",
                storedEvents.Count, aggregateType, aggregateId, version);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, 
                "Failed to save events for aggregate {AggregateType}:{AggregateId}",
                aggregateType, aggregateId);
            throw;
        }
    }

    /// <summary>
    /// Get all events for a specific aggregate
    /// </summary>
    public async Task<IEnumerable<StoredEvent>> GetEventsAsync(
        string aggregateId,
        string aggregateType,
        long fromVersion = 0,
        CancellationToken cancellationToken = default)
    {
        var events = await _context.StoredEvents
            .Where(e => e.AggregateId == aggregateId && 
                       e.AggregateType == aggregateType &&
                       e.AggregateVersion > fromVersion)
            .OrderBy(e => e.AggregateVersion)
            .ToListAsync(cancellationToken);

        _logger.LogDebug(
            "Retrieved {EventCount} events for aggregate {AggregateType}:{AggregateId} from version {FromVersion}",
            events.Count, aggregateType, aggregateId, fromVersion);

        return events;
    }

    /// <summary>
    /// Get events from a specific global sequence number
    /// </summary>
    public async Task<IEnumerable<StoredEvent>> GetEventsFromSequenceAsync(
        long fromSequence,
        int maxCount = 1000,
        CancellationToken cancellationToken = default)
    {
        var events = await _context.StoredEvents
            .Where(e => e.GlobalSequenceNumber > fromSequence)
            .OrderBy(e => e.GlobalSequenceNumber)
            .Take(maxCount)
            .ToListAsync(cancellationToken);

        _logger.LogDebug(
            "Retrieved {EventCount} events from global sequence {FromSequence}",
            events.Count, fromSequence);

        return events;
    }

    /// <summary>
    /// Get events by type for specific time range
    /// </summary>
    public async Task<IEnumerable<StoredEvent>> GetEventsByTypeAsync(
        string eventType,
        DateTime? from = null,
        DateTime? to = null,
        int maxCount = 1000,
        CancellationToken cancellationToken = default)
    {
        var query = _context.StoredEvents.Where(e => e.EventType == eventType);

        if (from.HasValue)
        {
            query = query.Where(e => e.OccurredOn >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(e => e.OccurredOn <= to.Value);
        }

        var events = await query
            .OrderBy(e => e.OccurredOn)
            .Take(maxCount)
            .ToListAsync(cancellationToken);

        _logger.LogDebug(
            "Retrieved {EventCount} events of type {EventType} between {From} and {To}",
            events.Count, eventType, from, to);

        return events;
    }

    /// <summary>
    /// Get events by correlation ID
    /// </summary>
    public async Task<IEnumerable<StoredEvent>> GetEventsByCorrelationIdAsync(
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        var events = await _context.StoredEvents
            .Where(e => e.CorrelationId == correlationId)
            .OrderBy(e => e.OccurredOn)
            .ToListAsync(cancellationToken);

        _logger.LogDebug(
            "Retrieved {EventCount} events with correlation ID {CorrelationId}",
            events.Count, correlationId);

        return events;
    }

    /// <summary>
    /// Get current version of an aggregate
    /// </summary>
    public async Task<long> GetAggregateVersionAsync(
        string aggregateId,
        string aggregateType,
        CancellationToken cancellationToken = default)
    {
        var maxVersion = await _context.StoredEvents
            .Where(e => e.AggregateId == aggregateId && e.AggregateType == aggregateType)
            .MaxAsync(e => (long?)e.AggregateVersion, cancellationToken);

        return maxVersion ?? 0;
    }

    /// <summary>
    /// Check if aggregate exists
    /// </summary>
    public async Task<bool> AggregateExistsAsync(
        string aggregateId,
        string aggregateType,
        CancellationToken cancellationToken = default)
    {
        return await _context.StoredEvents
            .AnyAsync(e => e.AggregateId == aggregateId && e.AggregateType == aggregateType,
                     cancellationToken);
    }

    /// <summary>
    /// Save aggregate snapshot
    /// </summary>
    public async Task SaveSnapshotAsync<T>(
        string aggregateId,
        string aggregateType,
        long version,
        T snapshot,
        CancellationToken cancellationToken = default) where T : class
    {
        var snapshotData = JsonSerializer.Serialize(snapshot);
        
        var eventStoreSnapshot = new EventStoreSnapshot
        {
            AggregateId = aggregateId,
            AggregateType = aggregateType,
            Version = version,
            SnapshotData = snapshotData,
            SnapshotType = typeof(T).Name,
            CreatedAt = DateTime.UtcNow
        };

        // Remove old snapshots
        var oldSnapshots = await _context.EventStoreSnapshots
            .Where(s => s.AggregateId == aggregateId && s.AggregateType == aggregateType)
            .ToListAsync(cancellationToken);

        _context.EventStoreSnapshots.RemoveRange(oldSnapshots);
        _context.EventStoreSnapshots.Add(eventStoreSnapshot);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Saved snapshot for aggregate {AggregateType}:{AggregateId} at version {Version}",
            aggregateType, aggregateId, version);
    }

    /// <summary>
    /// Get latest snapshot for aggregate
    /// </summary>
    public async Task<AggregateSnapshot<T>?> GetSnapshotAsync<T>(
        string aggregateId,
        string aggregateType,
        CancellationToken cancellationToken = default) where T : class
    {
        var snapshot = await _context.EventStoreSnapshots
            .Where(s => s.AggregateId == aggregateId && 
                       s.AggregateType == aggregateType &&
                       s.SnapshotType == typeof(T).Name)
            .OrderByDescending(s => s.Version)
            .FirstOrDefaultAsync(cancellationToken);

        if (snapshot == null)
        {
            return null;
        }

        try
        {
            var data = JsonSerializer.Deserialize<T>(snapshot.SnapshotData);
            
            return data != null 
                ? new AggregateSnapshot<T>(aggregateId, aggregateType, snapshot.Version, data)
                : null;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, 
                "Failed to deserialize snapshot for aggregate {AggregateType}:{AggregateId}",
                aggregateType, aggregateId);
            return null;
        }
    }
}

/// <summary>
/// Event serialization interface
/// Handles conversion between domain events and stored format
/// </summary>
public interface IEventSerializer
{
    string Serialize(IDomainEvent domainEvent);
    IDomainEvent Deserialize(string eventData, string eventType);
}

/// <summary>
/// JSON-based event serializer
/// </summary>
public class JsonEventSerializer : IEventSerializer
{
    private readonly ILogger<JsonEventSerializer> _logger;
    private readonly Dictionary<string, Type> _eventTypes;

    public JsonEventSerializer(ILogger<JsonEventSerializer> logger)
    {
        _logger = logger;
        _eventTypes = DiscoverEventTypes();
    }

    public string Serialize(IDomainEvent domainEvent)
    {
        try
        {
            return JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), new JsonSerializerOptions
            {
                WriteIndented = false,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to serialize event {EventType}", domainEvent.EventType);
            throw;
        }
    }

    public IDomainEvent Deserialize(string eventData, string eventType)
    {
        try
        {
            if (!_eventTypes.TryGetValue(eventType, out var type))
            {
                throw new InvalidOperationException($"Unknown event type: {eventType}");
            }

            var domainEvent = JsonSerializer.Deserialize(eventData, type, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            return (IDomainEvent)domainEvent!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to deserialize event {EventType}", eventType);
            throw;
        }
    }

    private static Dictionary<string, Type> DiscoverEventTypes()
    {
        var eventTypes = new Dictionary<string, Type>();
        
        var assemblies = AppDomain.CurrentDomain.GetAssemblies();
        
        foreach (var assembly in assemblies)
        {
            try
            {
                var types = assembly.GetTypes()
                    .Where(t => typeof(IDomainEvent).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

                foreach (var type in types)
                {
                    eventTypes[type.Name] = type;
                }
            }
            catch (ReflectionTypeLoadException)
            {
                // Skip assemblies that can't be loaded
            }
        }

        return eventTypes;
    }
}
