using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using ChthonPaymentGateway.Shared.Domain.Repositories;
using ChthonPaymentGateway.Shared.Infrastructure.Persistence;

namespace ChthonPaymentGateway.Order.Infrastructure.Repositories;

/// <summary>
/// Order repository implementation with Entity Framework Core for write operations
/// </summary>
public class OrderRepository : BaseRepository<OrderAggregate, Guid>, IOrderRepository<OrderAggregate>
{
    public OrderRepository(WriteDbContext context) : base(context)
    {
    }

    // Order-specific query methods
    public async Task<IEnumerable<OrderAggregate>> GetOrdersByMerchantIdAsync(
        Guid merchantId, 
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(o => o.MerchantId == merchantId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<OrderAggregate>> GetOrdersByStatusAsync(
        int status, 
        CancellationToken cancellationToken = default)
    {
        var orderStatus = (OrderStatus)status;
        return await _dbSet
            .Where(o => o.Status == orderStatus)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<OrderAggregate>> GetOrdersByDateRangeAsync(
        DateTime startDate, 
        DateTime endDate, 
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(o => o.CreatedAt >= startDate && o.CreatedAt <= endDate)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<OrderAggregate?> GetOrderByExternalIdAsync(
        string externalOrderId, 
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(o => o.ExternalOrderId == externalOrderId, cancellationToken);
    }

    public async Task<IEnumerable<OrderAggregate>> GetPendingOrdersAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(o => o.Status == OrderStatus.Pending)
            .OrderBy(o => o.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<OrderAggregate>> GetExpiredOrdersAsync(
        DateTime expiryThreshold, 
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(o => o.Status == OrderStatus.Pending && o.CreatedAt < expiryThreshold)
            .ToListAsync(cancellationToken);
    }

    // Order analytics methods
    public async Task<decimal> GetTotalOrderValueByMerchantAsync(
        Guid merchantId, 
        DateTime? startDate = null, 
        DateTime? endDate = null, 
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(o => o.MerchantId == merchantId);

        if (startDate.HasValue)
            query = query.Where(o => o.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(o => o.CreatedAt <= endDate.Value);

        return await query.SumAsync(o => o.Amount, cancellationToken);
    }

    public async Task<int> GetOrderCountByStatusAsync(
        int status, 
        DateTime? startDate = null, 
        DateTime? endDate = null, 
        CancellationToken cancellationToken = default)
    {
        var orderStatus = (OrderStatus)status;
        var query = _dbSet.Where(o => o.Status == orderStatus);

        if (startDate.HasValue)
            query = query.Where(o => o.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(o => o.CreatedAt <= endDate.Value);

        return await query.CountAsync(cancellationToken);
    }

    public async Task<decimal> GetAverageOrderValueAsync(
        Guid? merchantId = null, 
        DateTime? startDate = null, 
        DateTime? endDate = null, 
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();

        if (merchantId.HasValue)
            query = query.Where(o => o.MerchantId == merchantId.Value);

        if (startDate.HasValue)
            query = query.Where(o => o.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(o => o.CreatedAt <= endDate.Value);

        if (!await query.AnyAsync(cancellationToken))
            return 0;

        return await query.AverageAsync(o => o.Amount, cancellationToken);
    }

    public async Task<Dictionary<OrderStatus, int>> GetOrderStatusDistributionAsync(
        Guid? merchantId = null, 
        DateTime? startDate = null, 
        DateTime? endDate = null, 
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();

        if (merchantId.HasValue)
            query = query.Where(o => o.MerchantId == merchantId.Value);

        if (startDate.HasValue)
            query = query.Where(o => o.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(o => o.CreatedAt <= endDate.Value);

        var distribution = await query
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return distribution.ToDictionary(x => x.Status, x => x.Count);
    }
}

/// <summary>
/// Payment repository implementation with Entity Framework Core for write operations
/// </summary>
public class PaymentRepository : BaseRepository<PaymentAggregate, Guid>, IPaymentRepository<PaymentAggregate>
{
    public PaymentRepository(WriteDbContext context) : base(context)
    {
    }

    // Payment-specific query methods
    public async Task<IEnumerable<PaymentAggregate>> GetPaymentsByOrderIdAsync(
        Guid orderId, 
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(p => p.OrderId == orderId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<PaymentAggregate>> GetPaymentsByMerchantIdAsync(
        Guid merchantId, 
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(p => p.MerchantId == merchantId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<PaymentAggregate>> GetPaymentsByStatusAsync(
        int status, 
        CancellationToken cancellationToken = default)
    {
        var paymentStatus = (PaymentStatus)status;
        return await _dbSet
            .Where(p => p.Status == paymentStatus)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<PaymentAggregate>> GetPaymentsByMethodAsync(
        int method, 
        CancellationToken cancellationToken = default)
    {
        var paymentMethod = (PaymentMethod)method;
        return await _dbSet
            .Where(p => p.PaymentMethod == paymentMethod)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<PaymentAggregate?> GetPaymentByTransactionIdAsync(
        string transactionId, 
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(p => p.TransactionId == transactionId, cancellationToken);
    }

    public async Task<PaymentAggregate?> GetPaymentByGatewayTransactionIdAsync(
        string gatewayTransactionId, 
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(p => p.GatewayTransactionId == gatewayTransactionId, cancellationToken);
    }

    public async Task<IEnumerable<PaymentAggregate>> GetFailedPaymentsAsync(
        DateTime? startDate = null, 
        DateTime? endDate = null, 
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(p => p.Status == PaymentStatus.Failed);

        if (startDate.HasValue)
            query = query.Where(p => p.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(p => p.CreatedAt <= endDate.Value);

        return await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<PaymentAggregate>> GetPendingPaymentsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(p => p.Status == PaymentStatus.Pending || p.Status == PaymentStatus.Processing)
            .OrderBy(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    // Payment analytics methods
    public async Task<decimal> GetTotalPaymentVolumeAsync(
        DateTime? startDate = null, 
        DateTime? endDate = null, 
        Guid? merchantId = null, 
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(p => p.Status == PaymentStatus.Completed);

        if (merchantId.HasValue)
            query = query.Where(p => p.MerchantId == merchantId.Value);

        if (startDate.HasValue)
            query = query.Where(p => p.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(p => p.CreatedAt <= endDate.Value);

        return await query.SumAsync(p => p.Amount, cancellationToken);
    }

    public async Task<decimal> GetSuccessfulPaymentRateAsync(
        DateTime? startDate = null, 
        DateTime? endDate = null, 
        Guid? merchantId = null, 
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();

        if (merchantId.HasValue)
            query = query.Where(p => p.MerchantId == merchantId.Value);

        if (startDate.HasValue)
            query = query.Where(p => p.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(p => p.CreatedAt <= endDate.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        if (totalCount == 0) return 0;

        var successfulCount = await query
            .Where(p => p.Status == PaymentStatus.Completed)
            .CountAsync(cancellationToken);

        return (decimal)successfulCount / totalCount * 100;
    }

    public async Task<Dictionary<PaymentStatus, int>> GetPaymentStatusDistributionAsync(
        DateTime? startDate = null, 
        DateTime? endDate = null, 
        Guid? merchantId = null, 
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();

        if (merchantId.HasValue)
            query = query.Where(p => p.MerchantId == merchantId.Value);

        if (startDate.HasValue)
            query = query.Where(p => p.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(p => p.CreatedAt <= endDate.Value);

        var distribution = await query
            .GroupBy(p => p.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return distribution.ToDictionary(x => x.Status, x => x.Count);
    }

    public async Task<Dictionary<PaymentMethod, decimal>> GetPaymentVolumeByMethodAsync(
        DateTime? startDate = null, 
        DateTime? endDate = null, 
        Guid? merchantId = null, 
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(p => p.Status == PaymentStatus.Completed);

        if (merchantId.HasValue)
            query = query.Where(p => p.MerchantId == merchantId.Value);

        if (startDate.HasValue)
            query = query.Where(p => p.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(p => p.CreatedAt <= endDate.Value);

        var distribution = await query
            .GroupBy(p => p.PaymentMethod)
            .Select(g => new { Method = g.Key, Volume = g.Sum(p => p.Amount) })
            .ToListAsync(cancellationToken);

        return distribution.ToDictionary(x => x.Method, x => x.Volume);
    }
}

/// <summary>
/// Merchant repository implementation with Entity Framework Core for write operations
/// </summary>
public class MerchantRepository : BaseRepository<MerchantAggregate, Guid>, IMerchantRepository<MerchantAggregate>
{
    public MerchantRepository(WriteDbContext context) : base(context)
    {
    }

    // Merchant-specific query methods
    public async Task<MerchantAggregate?> GetMerchantByEmailAsync(
        string email, 
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(m => m.Email == email, cancellationToken);
    }

    public async Task<MerchantAggregate?> GetMerchantByApiKeyAsync(
        string apiKey, 
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(m => m.ApiKey == apiKey, cancellationToken);
    }

    public async Task<IEnumerable<MerchantAggregate>> GetMerchantsByStatusAsync(
        int status, 
        CancellationToken cancellationToken = default)
    {
        var merchantStatus = (MerchantStatus)status;
        return await _dbSet
            .Where(m => m.Status == merchantStatus)
            .OrderBy(m => m.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<MerchantAggregate>> GetActiveMerchantsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(m => m.Status == MerchantStatus.Active)
            .OrderBy(m => m.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<MerchantAggregate>> GetMerchantsRequiringKycAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(m => m.KycStatus == KycStatus.Pending || m.KycStatus == KycStatus.Required)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    // Merchant analytics methods
    public async Task<int> GetTotalMerchantCountAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet.CountAsync(cancellationToken);
    }

    public async Task<int> GetActiveMerchantCountAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(m => m.Status == MerchantStatus.Active)
            .CountAsync(cancellationToken);
    }
}

// Domain enums and types (these would be defined in domain layer)
public enum OrderStatus
{
    Pending, Confirmed, Processing, Completed, Cancelled, Expired
}

public enum PaymentStatus
{
    Pending, Processing, Completed, Failed, Cancelled, Refunded, PartiallyRefunded
}

public enum PaymentMethod
{
    CreditCard, DebitCard, BankTransfer, DigitalWallet, Cryptocurrency, BankAccount
}

public enum MerchantStatus
{
    Pending, Active, Suspended, Blocked, Closed
}

public enum KycStatus
{
    NotRequired, Required, Pending, Approved, Rejected
}

// Placeholder aggregate classes (these would be defined in domain layer)
public class OrderAggregate : IAggregateRoot<Guid>
{
    public Guid Id { get; set; }
    public Guid MerchantId { get; set; }
    public string? ExternalOrderId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class PaymentAggregate : IAggregateRoot<Guid>
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid MerchantId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public PaymentStatus Status { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string? TransactionId { get; set; }
    public string? GatewayTransactionId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class MerchantAggregate : IAggregateRoot<Guid>
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public MerchantStatus Status { get; set; }
    public KycStatus KycStatus { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive => Status == MerchantStatus.Active;
    public object? PaymentConfiguration { get; set; }
}
