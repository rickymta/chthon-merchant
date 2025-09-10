using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using ChthonPaymentGateway.IntegrationTests.Infrastructure;
using ChthonPaymentGateway.Shared.Domain.EventSourcing;
using ChthonPaymentGateway.Shared.Infrastructure.EventSourcing;

namespace ChthonPaymentGateway.IntegrationTests.EventSourcing;

/// <summary>
/// Integration tests for Event Store functionality
/// Tests event persistence, aggregate reconstruction, snapshots, and concurrency
/// </summary>
public class EventStoreTests : IntegrationTestBase
{
    private readonly IEventStore _eventStore;
    private readonly IEventSerializer _eventSerializer;

    public EventStoreTests(PaymentGatewayWebApplicationFactory<Program> factory) : base(factory)
    {
        _eventStore = GetService<IEventStore>();
        _eventSerializer = GetService<IEventSerializer>();
    }

    [Fact]
    public async Task SaveEvents_WithValidEvents_ShouldPersistSuccessfully()
    {
        // Arrange
        var aggregateId = Guid.NewGuid().ToString();
        var aggregateType = "TestAggregate";
        var events = new List<IDomainEvent>
        {
            new TestEvent(aggregateId, aggregateType, 1, "Event 1 data"),
            new TestEvent(aggregateId, aggregateType, 2, "Event 2 data"),
            new TestEvent(aggregateId, aggregateType, 3, "Event 3 data")
        };

        // Act
        await _eventStore.SaveEventsAsync(aggregateId, aggregateType, events, 0);

        // Assert
        var retrievedEvents = await _eventStore.GetEventsAsync(aggregateId, aggregateType);
        retrievedEvents.Should().HaveCount(3);
        
        var eventsList = retrievedEvents.ToList();
        eventsList[0].AggregateVersion.Should().Be(1);
        eventsList[1].AggregateVersion.Should().Be(2);
        eventsList[2].AggregateVersion.Should().Be(3);
    }

    [Fact]
    public async Task SaveEvents_WithConcurrencyConflict_ShouldThrowException()
    {
        // Arrange
        var aggregateId = Guid.NewGuid().ToString();
        var aggregateType = "ConcurrencyTestAggregate";
        
        var firstEvents = new List<IDomainEvent>
        {
            new TestEvent(aggregateId, aggregateType, 1, "First event")
        };
        
        var secondEvents = new List<IDomainEvent>
        {
            new TestEvent(aggregateId, aggregateType, 1, "Conflicting event")
        };

        // Act
        await _eventStore.SaveEventsAsync(aggregateId, aggregateType, firstEvents, 0);

        // Assert
        var act = async () => await _eventStore.SaveEventsAsync(aggregateId, aggregateType, secondEvents, 0);
        await act.Should().ThrowAsync<ConcurrencyException>()
            .WithMessage($"*{aggregateId}*");
    }

    [Fact]
    public async Task GetEvents_WithVersionRange_ShouldReturnCorrectEvents()
    {
        // Arrange
        var aggregateId = Guid.NewGuid().ToString();
        var aggregateType = "VersionRangeTestAggregate";
        
        var events = Enumerable.Range(1, 10)
            .Select(i => new TestEvent(aggregateId, aggregateType, i, $"Event {i}"))
            .Cast<IDomainEvent>()
            .ToList();

        await _eventStore.SaveEventsAsync(aggregateId, aggregateType, events, 0);

        // Act
        var retrievedEvents = await _eventStore.GetEventsAsync(aggregateId, aggregateType, fromVersion: 5);

        // Assert
        var eventsList = retrievedEvents.ToList();
        eventsList.Should().HaveCount(5); // Events 6-10
        eventsList.First().AggregateVersion.Should().Be(6);
        eventsList.Last().AggregateVersion.Should().Be(10);
    }

    [Fact]
    public async Task GetEventsByType_WithValidType_ShouldReturnMatchingEvents()
    {
        // Arrange
        var eventType = "TestEvent";
        var events1 = new List<IDomainEvent>
        {
            new TestEvent("agg1", "TestAggregate", 1, "Data 1")
        };
        var events2 = new List<IDomainEvent>
        {
            new TestEvent("agg2", "TestAggregate", 1, "Data 2")
        };

        await _eventStore.SaveEventsAsync("agg1", "TestAggregate", events1, 0);
        await _eventStore.SaveEventsAsync("agg2", "TestAggregate", events2, 0);

        // Act
        var retrievedEvents = await _eventStore.GetEventsByTypeAsync(eventType);

        // Assert
        retrievedEvents.Should().HaveCountGreaterOrEqualTo(2);
        retrievedEvents.Should().AllSatisfy(e => e.EventType.Should().Be(eventType));
    }

    [Fact]
    public async Task GetEventsByCorrelationId_WithValidId_ShouldReturnRelatedEvents()
    {
        // Arrange
        var correlationId = Guid.NewGuid().ToString();
        var event1 = new TestEvent("agg1", "TestAggregate", 1, "Data 1")
        {
            CorrelationId = correlationId
        };
        var event2 = new TestEvent("agg2", "TestAggregate", 1, "Data 2")
        {
            CorrelationId = correlationId
        };

        await _eventStore.SaveEventsAsync("agg1", "TestAggregate", new[] { event1 }, 0);
        await _eventStore.SaveEventsAsync("agg2", "TestAggregate", new[] { event2 }, 0);

        // Act
        var retrievedEvents = await _eventStore.GetEventsByCorrelationIdAsync(correlationId);

        // Assert
        retrievedEvents.Should().HaveCount(2);
        retrievedEvents.Should().AllSatisfy(e => e.CorrelationId.Should().Be(correlationId));
    }

    [Fact]
    public async Task SaveSnapshot_ShouldPersistAndRetrieveCorrectly()
    {
        // Arrange
        var aggregateId = Guid.NewGuid().ToString();
        var aggregateType = "SnapshotTestAggregate";
        var version = 10L;
        var snapshotData = new TestAggregateSnapshot
        {
            Id = aggregateId,
            Name = "Test Aggregate",
            Value = 42,
            LastUpdated = DateTime.UtcNow
        };

        // Act
        await _eventStore.SaveSnapshotAsync(aggregateId, aggregateType, version, snapshotData);
        var retrievedSnapshot = await _eventStore.GetSnapshotAsync<TestAggregateSnapshot>(aggregateId, aggregateType);

        // Assert
        retrievedSnapshot.Should().NotBeNull();
        retrievedSnapshot!.AggregateId.Should().Be(aggregateId);
        retrievedSnapshot.Version.Should().Be(version);
        retrievedSnapshot.Data.Id.Should().Be(aggregateId);
        retrievedSnapshot.Data.Name.Should().Be("Test Aggregate");
        retrievedSnapshot.Data.Value.Should().Be(42);
    }

    [Fact]
    public async Task GetAggregateVersion_WithExistingAggregate_ShouldReturnCorrectVersion()
    {
        // Arrange
        var aggregateId = Guid.NewGuid().ToString();
        var aggregateType = "VersionTestAggregate";
        
        var events = Enumerable.Range(1, 5)
            .Select(i => new TestEvent(aggregateId, aggregateType, i, $"Event {i}"))
            .Cast<IDomainEvent>()
            .ToList();

        await _eventStore.SaveEventsAsync(aggregateId, aggregateType, events, 0);

        // Act
        var version = await _eventStore.GetAggregateVersionAsync(aggregateId, aggregateType);

        // Assert
        version.Should().Be(5);
    }

    [Fact]
    public async Task AggregateExists_WithExistingAggregate_ShouldReturnTrue()
    {
        // Arrange
        var aggregateId = Guid.NewGuid().ToString();
        var aggregateType = "ExistenceTestAggregate";
        
        var events = new List<IDomainEvent>
        {
            new TestEvent(aggregateId, aggregateType, 1, "Test event")
        };

        await _eventStore.SaveEventsAsync(aggregateId, aggregateType, events, 0);

        // Act
        var exists = await _eventStore.AggregateExistsAsync(aggregateId, aggregateType);

        // Assert
        exists.Should().BeTrue();
    }

    [Fact]
    public async Task AggregateExists_WithNonExistentAggregate_ShouldReturnFalse()
    {
        // Arrange
        var aggregateId = Guid.NewGuid().ToString();
        var aggregateType = "NonExistentAggregate";

        // Act
        var exists = await _eventStore.AggregateExistsAsync(aggregateId, aggregateType);

        // Assert
        exists.Should().BeFalse();
    }

    [Fact]
    public async Task GetEventsFromSequence_ShouldReturnEventsInOrder()
    {
        // Arrange
        var tasks = new List<Task>();
        
        // Create events across multiple aggregates
        for (int i = 0; i < 5; i++)
        {
            var aggregateId = Guid.NewGuid().ToString();
            var events = new List<IDomainEvent>
            {
                new TestEvent(aggregateId, "SequenceTestAggregate", 1, $"Event for aggregate {i}")
            };
            
            tasks.Add(_eventStore.SaveEventsAsync(aggregateId, "SequenceTestAggregate", events, 0));
        }

        await Task.WhenAll(tasks);

        // Act
        var allEvents = await _eventStore.GetEventsFromSequenceAsync(0, maxCount: 100);

        // Assert
        var eventsList = allEvents.ToList();
        eventsList.Should().HaveCountGreaterOrEqualTo(5);
        eventsList.Should().BeInAscendingOrder(e => e.GlobalSequenceNumber);
    }

    [Fact]
    public async Task EventStore_HighConcurrency_ShouldMaintainConsistency()
    {
        // Arrange
        var aggregateId = Guid.NewGuid().ToString();
        var aggregateType = "ConcurrencyStressTestAggregate";
        const int concurrentOperations = 10;
        
        var tasks = new List<Task>();

        // Act - Perform concurrent operations
        for (int i = 0; i < concurrentOperations; i++)
        {
            int operationIndex = i;
            tasks.Add(Task.Run(async () =>
            {
                try
                {
                    var currentVersion = await _eventStore.GetAggregateVersionAsync(aggregateId, aggregateType);
                    var events = new List<IDomainEvent>
                    {
                        new TestEvent(aggregateId, aggregateType, currentVersion + 1, $"Concurrent event {operationIndex}")
                    };
                    
                    await _eventStore.SaveEventsAsync(aggregateId, aggregateType, events, currentVersion);
                }
                catch (ConcurrencyException)
                {
                    // Expected for some concurrent operations
                }
            }));
        }

        await Task.WhenAll(tasks);

        // Assert
        var finalVersion = await _eventStore.GetAggregateVersionAsync(aggregateId, aggregateType);
        var allEvents = await _eventStore.GetEventsAsync(aggregateId, aggregateType);
        
        finalVersion.Should().BeGreaterThan(0);
        allEvents.Should().HaveCount((int)finalVersion);
        
        // Verify event versions are sequential
        var eventsList = allEvents.OrderBy(e => e.AggregateVersion).ToList();
        for (int i = 0; i < eventsList.Count; i++)
        {
            eventsList[i].AggregateVersion.Should().Be(i + 1);
        }
    }
}

// Test event and aggregate classes
public class TestEvent : DomainEventBase
{
    public TestEvent(string aggregateId, string aggregateType, long aggregateVersion, string data)
        : base(aggregateId, aggregateType, aggregateVersion)
    {
        Data = data;
    }

    public string Data { get; }
}

public class TestAggregateSnapshot
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Value { get; set; }
    public DateTime LastUpdated { get; set; }
}
