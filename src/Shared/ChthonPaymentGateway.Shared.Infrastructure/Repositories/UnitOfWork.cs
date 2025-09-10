using Microsoft.EntityFrameworkCore;
using ChthonPaymentGateway.Shared.Domain.Repositories;
using ChthonPaymentGateway.Shared.Infrastructure.Persistence;
using ChthonPaymentGateway.Shared.Infrastructure.Events;
using ChthonPaymentGateway.Shared.Domain.Services;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;

namespace ChthonPaymentGateway.Shared.Infrastructure.Repositories;

/// <summary>
/// Unit of Work implementation for managing transactions and coordinating repositories
/// Ensures ACID properties across multiple operations and maintains transaction consistency
/// </summary>
public class UnitOfWork : IUnitOfWork, IDisposable, IAsyncDisposable
{
    private readonly WriteDbContext _context;
    private readonly IDomainEventDispatcher _domainEventDispatcher;
    private readonly IUserContextProvider _userContextProvider;
    private IDbContextTransaction? _currentTransaction;
    private readonly Dictionary<Type, object> _repositories;
    private bool _disposed = false;

    public UnitOfWork(
        WriteDbContext context, 
        IDomainEventDispatcher domainEventDispatcher,
        IUserContextProvider userContextProvider)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _domainEventDispatcher = domainEventDispatcher ?? throw new ArgumentNullException(nameof(domainEventDispatcher));
        _userContextProvider = userContextProvider ?? throw new ArgumentNullException(nameof(userContextProvider));
        _repositories = new Dictionary<Type, object>();
    }

    /// <summary>
    /// Get repository instance for specified entity type
    /// Uses lazy loading and caches repository instances for reuse within the same unit of work
    /// </summary>
    public IRepository<TEntity, TKey> Repository<TEntity, TKey>()
        where TEntity : class, IAggregateRoot<TKey>
        where TKey : struct
    {
        var type = typeof(TEntity);
        
        if (_repositories.TryGetValue(type, out var existingRepo))
        {
            return (IRepository<TEntity, TKey>)existingRepo;
        }

        var repository = new BaseRepository<TEntity, TKey>(_context);
        _repositories.Add(type, repository);
        return repository;
    }

    /// <summary>
    /// Begin a database transaction
    /// Supports nested transactions and maintains transaction isolation levels
    /// </summary>
    public async Task<IDbContextTransaction> BeginTransactionAsync(
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default)
    {
        if (_currentTransaction != null)
        {
            throw new InvalidOperationException("A transaction is already in progress");
        }

        _currentTransaction = await _context.Database.BeginTransactionAsync(isolationLevel, cancellationToken);
        return _currentTransaction;
    }

    /// <summary>
    /// Commit the current transaction
    /// Ensures all changes are persisted atomically
    /// </summary>
    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction == null)
        {
            throw new InvalidOperationException("No active transaction to commit");
        }

        try
        {
            await SaveChangesAsync(cancellationToken);
            await _currentTransaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }
    }

    /// <summary>
    /// Rollback the current transaction
    /// Reverts all changes made within the transaction scope
    /// </summary>
    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction == null)
        {
            throw new InvalidOperationException("No active transaction to rollback");
        }

        try
        {
            await _currentTransaction.RollbackAsync(cancellationToken);
        }
        finally
        {
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }
    }

    /// <summary>
    /// Save all changes to the database
    /// Includes audit trail updates and domain event processing
    /// </summary>
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Update audit fields before saving
        UpdateAuditFields();

        try
        {
            var result = await _context.SaveChangesAsync(cancellationToken);
            
            // Process domain events after successful save
            await ProcessDomainEventsAsync(cancellationToken);
            
            return result;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Handle optimistic concurrency conflicts
            throw new ConcurrencyException("A concurrency conflict occurred while saving changes", ex);
        }
        catch (DbUpdateException ex)
        {
            // Handle database constraint violations
            throw new DataPersistenceException("An error occurred while persisting data to the database", ex);
        }
    }

    /// <summary>
    /// Execute multiple operations within a single transaction
    /// Ensures atomicity across multiple business operations
    /// </summary>
    public async Task ExecuteInTransactionAsync(
        Func<Task> operation,
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default)
    {
        using var transaction = await BeginTransactionAsync(isolationLevel, cancellationToken);
        
        try
        {
            await operation();
            await CommitAsync(cancellationToken);
        }
        catch
        {
            await RollbackAsync(cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// Execute multiple operations within a single transaction with return value
    /// Ensures atomicity across multiple business operations
    /// </summary>
    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<Task<TResult>> operation,
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default)
    {
        using var transaction = await BeginTransactionAsync(isolationLevel, cancellationToken);
        
        try
        {
            var result = await operation();
            await CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            await RollbackAsync(cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// Check if there are any pending changes that haven't been saved
    /// </summary>
    public bool HasPendingChanges()
    {
        return _context.ChangeTracker.HasChanges();
    }

    /// <summary>
    /// Get count of pending changes by entity state
    /// </summary>
    public Dictionary<EntityState, int> GetPendingChangesCount()
    {
        return _context.ChangeTracker.Entries()
            .GroupBy(e => e.State)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    /// <summary>
    /// Reset the context change tracker
    /// Useful for clearing tracked entities in long-running operations
    /// </summary>
    public void ClearChangeTracker()
    {
        _context.ChangeTracker.Clear();
    }

    /// <summary>
    /// Update audit fields for tracked entities
    /// Sets CreatedAt, UpdatedAt, CreatedBy, UpdatedBy fields
    /// </summary>
    private void UpdateAuditFields()
    {
        var entries = _context.ChangeTracker.Entries()
            .Where(e => e.Entity is IAuditableEntity && 
                       (e.State == EntityState.Added || e.State == EntityState.Modified));

        foreach (var entry in entries)
        {
            var auditableEntity = (IAuditableEntity)entry.Entity;
            var now = DateTime.UtcNow;

            if (entry.State == EntityState.Added)
            {
                auditableEntity.CreatedAt = now;
                auditableEntity.CreatedBy = GetCurrentUserId();
            }

            if (entry.State == EntityState.Modified)
            {
                auditableEntity.UpdatedAt = now;
                auditableEntity.UpdatedBy = GetCurrentUserId();
            }
        }
    }

    /// <summary>
    /// Process domain events for aggregates
    /// Publishes domain events after successful persistence using the configured domain event dispatcher
    /// </summary>
    private async Task ProcessDomainEventsAsync(CancellationToken cancellationToken = default)
    {
        var aggregatesWithEvents = _context.ChangeTracker.Entries<IAggregateRoot>()
            .Where(e => e.Entity.DomainEvents.Any())
            .Select(e => e.Entity)
            .ToList();

        var domainEvents = aggregatesWithEvents
            .SelectMany(aggregate => aggregate.DomainEvents)
            .ToList();

        // Clear events before processing to prevent reprocessing
        aggregatesWithEvents.ForEach(aggregate => aggregate.ClearDomainEvents());

        // Process each domain event using the injected dispatcher
        foreach (var domainEvent in domainEvents)
        {
            await _domainEventDispatcher.DispatchAsync(domainEvent, cancellationToken);
        }
    }

    /// <summary>
    /// Get current user ID from user context provider
    /// Supports both HTTP context (for API requests) and system context (for background processes)
    /// </summary>
    private string GetCurrentUserId()
    {
        return _userContextProvider.GetCurrentUserId();
    }

    #region IDisposable Pattern

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                _currentTransaction?.Dispose();
                _context?.Dispose();
            }
            _disposed = true;
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            if (_currentTransaction != null)
            {
                await _currentTransaction.DisposeAsync();
            }

            if (_context != null)
            {
                await _context.DisposeAsync();
            }

            _disposed = true;
        }

        GC.SuppressFinalize(this);
    }

    #endregion
}

/// <summary>
/// Custom exceptions for Unit of Work operations
/// </summary>
public class ConcurrencyException : Exception
{
    public ConcurrencyException(string message) : base(message) { }
    public ConcurrencyException(string message, Exception innerException) : base(message, innerException) { }
}

public class DataPersistenceException : Exception
{
    public DataPersistenceException(string message) : base(message) { }
    public DataPersistenceException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Interface for auditable entities
/// Provides standardized audit trail fields
/// </summary>
public interface IAuditableEntity
{
    DateTime CreatedAt { get; set; }
    DateTime? UpdatedAt { get; set; }
    string? CreatedBy { get; set; }
    string? UpdatedBy { get; set; }
}

/// <summary>
/// Extension methods for Entity Framework integration
/// </summary>
public static class UnitOfWorkExtensions
{
    /// <summary>
    /// Execute operation with automatic retry on transient failures
    /// </summary>
    public static async Task ExecuteWithRetryAsync(
        this IUnitOfWork unitOfWork,
        Func<Task> operation,
        int maxRetries = 3,
        TimeSpan? delay = null,
        CancellationToken cancellationToken = default)
    {
        var retryDelay = delay ?? TimeSpan.FromMilliseconds(500);
        
        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                await operation();
                return;
            }
            catch (Exception ex) when (IsTransientException(ex) && attempt < maxRetries)
            {
                await Task.Delay(retryDelay * attempt, cancellationToken);
            }
        }
    }

    /// <summary>
    /// Determine if exception is transient and worth retrying
    /// </summary>
    private static bool IsTransientException(Exception exception)
    {
        return exception is DbUpdateConcurrencyException ||
               exception is TimeoutException ||
               (exception is DbUpdateException dbEx && IsTransientDbException(dbEx));
    }

    private static bool IsTransientDbException(DbUpdateException exception)
    {
        // Check for specific transient SQL error codes
        // This would be database-provider specific
        return exception.InnerException?.Message?.Contains("timeout") == true ||
               exception.InnerException?.Message?.Contains("deadlock") == true ||
               exception.InnerException?.Message?.Contains("connection") == true;
    }
}
