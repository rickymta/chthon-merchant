using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using System.Linq.Expressions;
using ChthonPaymentGateway.Shared.Domain.Repositories;
using ChthonPaymentGateway.Shared.Infrastructure.Persistence;

namespace ChthonPaymentGateway.Shared.Infrastructure.Repositories.MongoDB;

/// <summary>
/// MongoDB implementation of read-only repository for CQRS queries
/// Optimized for high-performance read operations with projections
/// </summary>
/// <typeparam name="TEntity">Entity type</typeparam>
/// <typeparam name="TKey">Entity key type</typeparam>
public class MongoReadRepository<TEntity, TKey> : IReadOnlyRepository<TEntity, TKey>
    where TEntity : class, IAggregateRoot<TKey>
    where TKey : notnull
{
    private readonly IMongoCollection<TEntity> _collection;
    private readonly ILogger<MongoReadRepository<TEntity, TKey>> _logger;

    public MongoReadRepository(
        IMongoDatabase database,
        ILogger<MongoReadRepository<TEntity, TKey>> logger)
    {
        var collectionName = GetCollectionName();
        _collection = database.GetCollection<TEntity>(collectionName);
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default)
    {
        try
        {
            var filter = Builders<TEntity>.Filter.Eq(x => x.Id, id);
            return await _collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting {EntityType} by ID {Id}", typeof(TEntity).Name, id);
            throw;
        }
    }

    public async Task<IEnumerable<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _collection.Find(_ => true).ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all {EntityType}", typeof(TEntity).Name);
            throw;
        }
    }

    public async Task<IEnumerable<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _collection.Find(predicate).ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error finding {EntityType} with predicate", typeof(TEntity).Name);
            throw;
        }
    }

    public async Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _collection.Find(predicate).FirstOrDefaultAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error finding first {EntityType} with predicate", typeof(TEntity).Name);
            throw;
        }
    }

    public async Task<bool> ExistsAsync(TKey id, CancellationToken cancellationToken = default)
    {
        try
        {
            var filter = Builders<TEntity>.Filter.Eq(x => x.Id, id);
            var count = await _collection.CountDocumentsAsync(filter, null, cancellationToken);
            return count > 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking existence of {EntityType} with ID {Id}", typeof(TEntity).Name, id);
            throw;
        }
    }

    public async Task<bool> ExistsAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        try
        {
            var count = await _collection.CountDocumentsAsync(predicate, null, cancellationToken);
            return count > 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking existence of {EntityType} with predicate", typeof(TEntity).Name);
            throw;
        }
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var count = await _collection.CountDocumentsAsync(_ => true, null, cancellationToken);
            return (int)count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error counting {EntityType}", typeof(TEntity).Name);
            throw;
        }
    }

    public async Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        try
        {
            var count = await _collection.CountDocumentsAsync(predicate, null, cancellationToken);
            return (int)count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error counting {EntityType} with predicate", typeof(TEntity).Name);
            throw;
        }
    }

    public async Task<IEnumerable<TEntity>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<TEntity, bool>>? predicate = null,
        Expression<Func<TEntity, object>>? orderBy = null,
        bool ascending = true,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var findOptions = new FindOptions<TEntity>
            {
                Skip = (pageNumber - 1) * pageSize,
                Limit = pageSize
            };

            // Apply sorting if specified
            if (orderBy != null)
            {
                var sortDefinition = ascending
                    ? Builders<TEntity>.Sort.Ascending(orderBy)
                    : Builders<TEntity>.Sort.Descending(orderBy);
                findOptions.Sort = sortDefinition;
            }

            var filter = predicate ?? (_ => true);
            return await _collection.Find(filter, findOptions).ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting paged {EntityType}", typeof(TEntity).Name);
            throw;
        }
    }

    public async Task<(IEnumerable<TEntity> Items, int TotalCount)> GetPagedWithCountAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<TEntity, bool>>? predicate = null,
        Expression<Func<TEntity, object>>? orderBy = null,
        bool ascending = true,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var filter = predicate ?? (_ => true);
            
            // Get total count
            var totalCount = await _collection.CountDocumentsAsync(filter, null, cancellationToken);

            // Get paged items
            var findOptions = new FindOptions<TEntity>
            {
                Skip = (pageNumber - 1) * pageSize,
                Limit = pageSize
            };

            if (orderBy != null)
            {
                var sortDefinition = ascending
                    ? Builders<TEntity>.Sort.Ascending(orderBy)
                    : Builders<TEntity>.Sort.Descending(orderBy);
                findOptions.Sort = sortDefinition;
            }

            var items = await _collection.Find(filter, findOptions).ToListAsync(cancellationToken);

            return (items, (int)totalCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting paged {EntityType} with count", typeof(TEntity).Name);
            throw;
        }
    }

    private static string GetCollectionName()
    {
        var entityName = typeof(TEntity).Name;
        // Convert PascalCase to snake_case for MongoDB collection names
        return ConvertToSnakeCase(entityName.Replace("Aggregate", ""));
    }

    private static string ConvertToSnakeCase(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        var result = new List<char> { char.ToLower(input[0]) };
        
        for (int i = 1; i < input.Length; i++)
        {
            if (char.IsUpper(input[i]))
            {
                result.Add('_');
                result.Add(char.ToLower(input[i]));
            }
            else
            {
                result.Add(input[i]);
            }
        }

        return new string(result.ToArray());
    }
}

/// <summary>
/// MongoDB context for read operations in CQRS pattern
/// </summary>
public class MongoReadDbContext : IReadDbContext
{
    private readonly IMongoDatabase _database;
    private readonly ILogger<MongoReadDbContext> _logger;

    public MongoReadDbContext(IMongoDatabase database, ILogger<MongoReadDbContext> logger)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<TEntity?> GetByIdAsync<TEntity, TKey>(TKey id, CancellationToken cancellationToken = default)
        where TEntity : class, IAggregateRoot<TKey>
        where TKey : notnull
    {
        var collection = GetCollection<TEntity>();
        var filter = Builders<TEntity>.Filter.Eq(x => x.Id, id);
        return await collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IEnumerable<TEntity>> GetAllAsync<TEntity>(CancellationToken cancellationToken = default)
        where TEntity : class
    {
        var collection = GetCollection<TEntity>();
        return await collection.Find(_ => true).ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<TEntity>> FindAsync<TEntity>(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        where TEntity : class
    {
        var collection = GetCollection<TEntity>();
        return await collection.Find(predicate).ToListAsync(cancellationToken);
    }

    public async Task<TEntity?> FirstOrDefaultAsync<TEntity>(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        where TEntity : class
    {
        var collection = GetCollection<TEntity>();
        return await collection.Find(predicate).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync<TEntity, TKey>(TKey id, CancellationToken cancellationToken = default)
        where TEntity : class, IAggregateRoot<TKey>
        where TKey : notnull
    {
        var collection = GetCollection<TEntity>();
        var filter = Builders<TEntity>.Filter.Eq(x => x.Id, id);
        var count = await collection.CountDocumentsAsync(filter, null, cancellationToken);
        return count > 0;
    }

    public async Task<bool> ExistsAsync<TEntity>(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        where TEntity : class
    {
        var collection = GetCollection<TEntity>();
        var count = await collection.CountDocumentsAsync(predicate, null, cancellationToken);
        return count > 0;
    }

    public async Task<int> CountAsync<TEntity>(CancellationToken cancellationToken = default)
        where TEntity : class
    {
        var collection = GetCollection<TEntity>();
        var count = await collection.CountDocumentsAsync(_ => true, null, cancellationToken);
        return (int)count;
    }

    public async Task<int> CountAsync<TEntity>(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        where TEntity : class
    {
        var collection = GetCollection<TEntity>();
        var count = await collection.CountDocumentsAsync(predicate, null, cancellationToken);
        return (int)count;
    }

    public async Task<IEnumerable<TEntity>> GetPagedAsync<TEntity>(
        int pageNumber,
        int pageSize,
        Expression<Func<TEntity, bool>>? predicate = null,
        Expression<Func<TEntity, object>>? orderBy = null,
        bool ascending = true,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        var collection = GetCollection<TEntity>();
        
        var findOptions = new FindOptions<TEntity>
        {
            Skip = (pageNumber - 1) * pageSize,
            Limit = pageSize
        };

        if (orderBy != null)
        {
            var sortDefinition = ascending
                ? Builders<TEntity>.Sort.Ascending(orderBy)
                : Builders<TEntity>.Sort.Descending(orderBy);
            findOptions.Sort = sortDefinition;
        }

        var filter = predicate ?? (_ => true);
        return await collection.Find(filter, findOptions).ToListAsync(cancellationToken);
    }

    public async Task<(IEnumerable<TEntity> Items, int TotalCount)> GetPagedWithCountAsync<TEntity>(
        int pageNumber,
        int pageSize,
        Expression<Func<TEntity, bool>>? predicate = null,
        Expression<Func<TEntity, object>>? orderBy = null,
        bool ascending = true,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        var collection = GetCollection<TEntity>();
        var filter = predicate ?? (_ => true);

        // Get total count
        var totalCount = await collection.CountDocumentsAsync(filter, null, cancellationToken);

        // Get paged items
        var findOptions = new FindOptions<TEntity>
        {
            Skip = (pageNumber - 1) * pageSize,
            Limit = pageSize
        };

        if (orderBy != null)
        {
            var sortDefinition = ascending
                ? Builders<TEntity>.Sort.Ascending(orderBy)
                : Builders<TEntity>.Sort.Descending(orderBy);
            findOptions.Sort = sortDefinition;
        }

        var items = await collection.Find(filter, findOptions).ToListAsync(cancellationToken);

        return (items, (int)totalCount);
    }

    private IMongoCollection<TEntity> GetCollection<TEntity>()
    {
        var entityName = typeof(TEntity).Name;
        var collectionName = ConvertToSnakeCase(entityName.Replace("Aggregate", ""));
        return _database.GetCollection<TEntity>(collectionName);
    }

    private static string ConvertToSnakeCase(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        var result = new List<char> { char.ToLower(input[0]) };
        
        for (int i = 1; i < input.Length; i++)
        {
            if (char.IsUpper(input[i]))
            {
                result.Add('_');
                result.Add(char.ToLower(input[i]));
            }
            else
            {
                result.Add(input[i]);
            }
        }

        return new string(result.ToArray());
    }
}
