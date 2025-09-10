using ChthonPaymentGateway.Shared.Domain.Common;
using ChthonPaymentGateway.Shared.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using MediatR;

namespace ChthonPaymentGateway.Shared.Infrastructure.Events;

/// <summary>
/// Interface for domain event dispatcher
/// </summary>
public interface IDomainEventDispatcher
{
    /// <summary>
    /// Dispatch a single domain event
    /// </summary>
    Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Dispatch multiple domain events
    /// </summary>
    Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default);
}

/// <summary>
/// MediatR-based domain event dispatcher
/// </summary>
public class MediatRDomainEventDispatcher : IDomainEventDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MediatRDomainEventDispatcher> _logger;

    public MediatRDomainEventDispatcher(
        IServiceProvider serviceProvider,
        ILogger<MediatRDomainEventDispatcher> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Dispatching domain event {EventType} with ID {EventId}", 
            domainEvent.GetType().Name, domainEvent.Id);

        try
        {
            // Try to get MediatR if available, otherwise skip
            var mediator = _serviceProvider.GetService<IMediator>();
            if (mediator != null)
            {
                await mediator.Publish(domainEvent, cancellationToken);
                
                _logger.LogDebug("Successfully dispatched domain event {EventType} with ID {EventId}", 
                    domainEvent.GetType().Name, domainEvent.Id);
            }
            else
            {
                _logger.LogWarning("MediatR not available, domain event {EventType} with ID {EventId} was not dispatched", 
                    domainEvent.GetType().Name, domainEvent.Id);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to dispatch domain event {EventType} with ID {EventId}", 
                domainEvent.GetType().Name, domainEvent.Id);
            
            // Don't rethrow - we don't want domain event failures to break the main transaction
            // In production, you might want to store failed events in an outbox for retry
        }
    }

    public async Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
    {
        var eventsList = domainEvents.ToList();
        
        _logger.LogDebug("Dispatching {EventCount} domain events", eventsList.Count);

        foreach (var domainEvent in eventsList)
        {
            await DispatchAsync(domainEvent, cancellationToken);
        }
    }
}

/// <summary>
/// Outbox pattern domain event dispatcher
/// Stores events in outbox table for reliable delivery
/// </summary>
public class OutboxDomainEventDispatcher : IDomainEventDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OutboxDomainEventDispatcher> _logger;

    public OutboxDomainEventDispatcher(
        IServiceProvider serviceProvider,
        ILogger<OutboxDomainEventDispatcher> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        await DispatchAsync(new[] { domainEvent }, cancellationToken);
    }

    public async Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
    {
        var eventsList = domainEvents.ToList();
        
        _logger.LogDebug("Storing {EventCount} domain events in outbox", eventsList.Count);

        try
        {
            // Get database context to store outbox events
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetService<WriteDbContext>();
            
            if (dbContext == null)
            {
                _logger.LogWarning("Database context not available, domain events will not be stored in outbox");
                return;
            }

            foreach (var domainEvent in eventsList)
            {
                var outboxEvent = new OutboxEvent(
                    domainEvent.GetType().Name,
                    JsonSerializer.Serialize(domainEvent),
                    domainEvent.OccurredOn);

                dbContext.OutboxEvents.Add(outboxEvent);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            
            _logger.LogDebug("Successfully stored {EventCount} domain events in outbox", eventsList.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to store domain events in outbox");
            throw; // Rethrow for outbox pattern as this is critical
        }
    }
}

/// <summary>
/// Composite domain event dispatcher that uses multiple strategies
/// </summary>
public class CompositeDomainEventDispatcher : IDomainEventDispatcher
{
    private readonly IDomainEventDispatcher _primaryDispatcher;
    private readonly IDomainEventDispatcher _fallbackDispatcher;
    private readonly ILogger<CompositeDomainEventDispatcher> _logger;

    public CompositeDomainEventDispatcher(
        MediatRDomainEventDispatcher primaryDispatcher,
        OutboxDomainEventDispatcher fallbackDispatcher,
        ILogger<CompositeDomainEventDispatcher> logger)
    {
        _primaryDispatcher = primaryDispatcher;
        _fallbackDispatcher = fallbackDispatcher;
        _logger = logger;
    }

    public async Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        await DispatchAsync(new[] { domainEvent }, cancellationToken);
    }

    public async Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
    {
        // Try immediate dispatch first
        try
        {
            await _primaryDispatcher.DispatchAsync(domainEvents, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Primary dispatcher failed, using fallback outbox pattern");
        }

        // Always store in outbox for reliability
        await _fallbackDispatcher.DispatchAsync(domainEvents, cancellationToken);
    }
}
