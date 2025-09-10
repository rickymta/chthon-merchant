using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Distributed;
using ChthonPaymentGateway.Shared.Contracts.Orders.Queries;
using ChthonPaymentGateway.Shared.Contracts.Common;
using ChthonPaymentGateway.Shared.Domain.Repositories;
using ChthonPaymentGateway.Shared.Application.Behaviors;
using System.Text.Json;

namespace ChthonPaymentGateway.Order.Application.Handlers.Queries;

/// <summary>
/// Handler for getting order by ID query
/// Implements caching strategy for improved performance
/// </summary>
public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, Result<OrderDto>>, ICacheableQuery
{
    private readonly IReadOnlyRepository<OrderAggregate, Guid> _orderRepository;
    private readonly ILogger<GetOrderByIdQueryHandler> _logger;

    public GetOrderByIdQueryHandler(
        IReadOnlyRepository<OrderAggregate, Guid> orderRepository,
        ILogger<GetOrderByIdQueryHandler> logger)
    {
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Result<OrderDto>> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogDebug("Retrieving order {OrderId}", request.OrderId);

            var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
            if (order == null)
            {
                _logger.LogWarning("Order {OrderId} not found", request.OrderId);
                return Result<OrderDto>.Failure("Order not found", "ORDER_NOT_FOUND");
            }

            var orderDto = MapToOrderDto(order);
            return Result<OrderDto>.Success(orderDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving order {OrderId}", request.OrderId);
            return Result<OrderDto>.Failure("Failed to retrieve order", "RETRIEVAL_FAILED");
        }
    }

    public string GetCacheKey(object request)
    {
        if (request is GetOrderByIdQuery query)
        {
            return $"order:id:{query.OrderId}";
        }
        return string.Empty;
    }

    public TimeSpan CacheDuration => TimeSpan.FromMinutes(15);

    public bool ShouldCache(object request) => request is GetOrderByIdQuery;

    private static OrderDto MapToOrderDto(OrderAggregate order)
    {
        return new OrderDto
        {
            Id = order.Id,
            MerchantId = order.MerchantId,
            ExternalOrderId = order.ExternalOrderId,
            Amount = order.Amount,
            Currency = order.Currency,
            Status = order.Status.ToString(),
            Description = order.Description,
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt,
            CustomerInfo = MapCustomerInfoDto(order.CustomerInfo),
            OrderItems = MapOrderItemsDto(order.OrderItems),
            Metadata = order.Metadata
        };
    }

    private static OrderCustomerInfoDto? MapCustomerInfoDto(CustomerInfo? customerInfo)
    {
        if (customerInfo == null) return null;

        return new OrderCustomerInfoDto
        {
            Email = customerInfo.Email,
            FirstName = customerInfo.FirstName,
            LastName = customerInfo.LastName,
            Phone = customerInfo.Phone,
            Address = customerInfo.Address != null ? new OrderAddressDto
            {
                Street = customerInfo.Address.Street,
                City = customerInfo.Address.City,
                State = customerInfo.Address.State,
                PostalCode = customerInfo.Address.PostalCode,
                Country = customerInfo.Address.Country
            } : null
        };
    }

    private static List<OrderItemDto> MapOrderItemsDto(List<OrderItem> orderItems)
    {
        return orderItems.Select(item => new OrderItemDto
        {
            ProductId = item.ProductId,
            Name = item.Name,
            Description = item.Description,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            TotalPrice = item.TotalPrice,
            Metadata = item.Metadata
        }).ToList();
    }
}

/// <summary>
/// Handler for getting orders by merchant ID with pagination
/// </summary>
public class GetOrdersByMerchantQueryHandler : IRequestHandler<GetOrdersByMerchantQuery, Result<PagedResult<OrderDto>>>, ICacheableQuery
{
    private readonly IOrderRepository<OrderAggregate> _orderRepository;
    private readonly ILogger<GetOrdersByMerchantQueryHandler> _logger;

    public GetOrdersByMerchantQueryHandler(
        IOrderRepository<OrderAggregate> orderRepository,
        ILogger<GetOrdersByMerchantQueryHandler> logger)
    {
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Result<PagedResult<OrderDto>>> Handle(GetOrdersByMerchantQuery request, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogDebug("Retrieving orders for merchant {MerchantId}, page {PageNumber}, size {PageSize}",
                request.MerchantId, request.PageNumber, request.PageSize);

            var orders = await _orderRepository.GetOrdersByMerchantIdAsync(request.MerchantId, cancellationToken);
            
            // Apply filtering if specified
            if (!string.IsNullOrEmpty(request.Status))
            {
                if (Enum.TryParse<OrderStatus>(request.Status, true, out var statusFilter))
                {
                    orders = orders.Where(o => o.Status == statusFilter);
                }
            }

            if (request.StartDate.HasValue)
            {
                orders = orders.Where(o => o.CreatedAt >= request.StartDate.Value);
            }

            if (request.EndDate.HasValue)
            {
                orders = orders.Where(o => o.CreatedAt <= request.EndDate.Value);
            }

            // Apply sorting
            orders = request.SortDirection?.ToLower() == "desc"
                ? orders.OrderByDescending(o => o.CreatedAt)
                : orders.OrderBy(o => o.CreatedAt);

            // Apply pagination
            var totalCount = orders.Count();
            var pagedOrders = orders
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToList();

            var orderDtos = pagedOrders.Select(MapToOrderDto).ToList();

            var pagedResult = new PagedResult<OrderDto>
            {
                Items = orderDtos,
                TotalCount = totalCount,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / request.PageSize)
            };

            return Result<PagedResult<OrderDto>>.Success(pagedResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving orders for merchant {MerchantId}", request.MerchantId);
            return Result<PagedResult<OrderDto>>.Failure("Failed to retrieve orders", "RETRIEVAL_FAILED");
        }
    }

    public string GetCacheKey(object request)
    {
        if (request is GetOrdersByMerchantQuery query)
        {
            var key = $"orders:merchant:{query.MerchantId}:page:{query.PageNumber}:size:{query.PageSize}";
            if (!string.IsNullOrEmpty(query.Status)) key += $":status:{query.Status}";
            if (query.StartDate.HasValue) key += $":start:{query.StartDate:yyyyMMdd}";
            if (query.EndDate.HasValue) key += $":end:{query.EndDate:yyyyMMdd}";
            if (!string.IsNullOrEmpty(query.SortDirection)) key += $":sort:{query.SortDirection}";
            return key;
        }
        return string.Empty;
    }

    public TimeSpan CacheDuration => TimeSpan.FromMinutes(5);
    public bool ShouldCache(object request) => true;

    private static OrderDto MapToOrderDto(OrderAggregate order)
    {
        return new OrderDto
        {
            Id = order.Id,
            MerchantId = order.MerchantId,
            ExternalOrderId = order.ExternalOrderId,
            Amount = order.Amount,
            Currency = order.Currency,
            Status = order.Status.ToString(),
            Description = order.Description,
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt,
            // For list queries, we might want to exclude detailed info to improve performance
            CustomerInfo = null, // Exclude for performance
            OrderItems = new List<OrderItemDto>(), // Exclude for performance
            Metadata = order.Metadata
        };
    }
}

/// <summary>
/// Handler for getting order analytics
/// </summary>
public class GetOrderAnalyticsQueryHandler : IRequestHandler<GetOrderAnalyticsQuery, Result<OrderAnalyticsDto>>, ICacheableQuery
{
    private readonly IOrderRepository<OrderAggregate> _orderRepository;
    private readonly ILogger<GetOrderAnalyticsQueryHandler> _logger;

    public GetOrderAnalyticsQueryHandler(
        IOrderRepository<OrderAggregate> orderRepository,
        ILogger<GetOrderAnalyticsQueryHandler> logger)
    {
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Result<OrderAnalyticsDto>> Handle(GetOrderAnalyticsQuery request, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogDebug("Calculating order analytics for merchant {MerchantId} from {StartDate} to {EndDate}",
                request.MerchantId, request.StartDate, request.EndDate);

            // Get total order value
            var totalOrderValue = await _orderRepository.GetTotalOrderValueByMerchantAsync(
                request.MerchantId, request.StartDate, request.EndDate, cancellationToken);

            // Get order counts by status
            var orderStatusDistribution = await _orderRepository.GetOrderStatusDistributionAsync(
                request.MerchantId, request.StartDate, request.EndDate, cancellationToken);

            // Get average order value
            var averageOrderValue = await _orderRepository.GetAverageOrderValueAsync(
                request.MerchantId, request.StartDate, request.EndDate, cancellationToken);

            // Calculate total order count
            var totalOrderCount = orderStatusDistribution.Values.Sum();

            // Calculate completion rate
            var completedOrders = orderStatusDistribution.GetValueOrDefault(OrderStatus.Completed, 0);
            var completionRate = totalOrderCount > 0 ? (decimal)completedOrders / totalOrderCount * 100 : 0;

            var analytics = new OrderAnalyticsDto
            {
                MerchantId = request.MerchantId,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                TotalOrderValue = totalOrderValue,
                TotalOrderCount = totalOrderCount,
                AverageOrderValue = averageOrderValue,
                CompletionRate = completionRate,
                OrderStatusDistribution = orderStatusDistribution.ToDictionary(
                    kvp => kvp.Key.ToString(),
                    kvp => kvp.Value)
            };

            return Result<OrderAnalyticsDto>.Success(analytics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating order analytics for merchant {MerchantId}", request.MerchantId);
            return Result<OrderAnalyticsDto>.Failure("Failed to calculate analytics", "ANALYTICS_FAILED");
        }
    }

    public string GetCacheKey(object request)
    {
        if (request is GetOrderAnalyticsQuery query)
        {
            return $"analytics:orders:merchant:{query.MerchantId}:start:{query.StartDate:yyyyMMdd}:end:{query.EndDate:yyyyMMdd}";
        }
        return string.Empty;
    }

    public TimeSpan CacheDuration => TimeSpan.FromMinutes(30);
    public bool ShouldCache(object request) => true;
}

/// <summary>
/// Handler for searching orders with advanced filtering
/// </summary>
public class SearchOrdersQueryHandler : IRequestHandler<SearchOrdersQuery, Result<PagedResult<OrderDto>>>
{
    private readonly IOrderRepository<OrderAggregate> _orderRepository;
    private readonly ILogger<SearchOrdersQueryHandler> _logger;

    public SearchOrdersQueryHandler(
        IOrderRepository<OrderAggregate> orderRepository,
        ILogger<SearchOrdersQueryHandler> logger)
    {
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Result<PagedResult<OrderDto>>> Handle(SearchOrdersQuery request, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogDebug("Searching orders with criteria: {SearchCriteria}", JsonSerializer.Serialize(request));

            // Build search predicate
            var specification = new OrderSearchSpecification(request);
            
            // Get paged results with count
            var (orders, totalCount) = await _orderRepository.GetPagedWithCountAsync(
                pageNumber: request.PageNumber,
                pageSize: request.PageSize,
                predicate: specification.ToExpression(),
                orderBy: o => o.CreatedAt,
                ascending: request.SortDirection?.ToLower() != "desc",
                cancellationToken: cancellationToken);

            var orderDtos = orders.Select(MapToOrderDto).ToList();

            var pagedResult = new PagedResult<OrderDto>
            {
                Items = orderDtos,
                TotalCount = totalCount,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / request.PageSize)
            };

            return Result<PagedResult<OrderDto>>.Success(pagedResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching orders");
            return Result<PagedResult<OrderDto>>.Failure("Failed to search orders", "SEARCH_FAILED");
        }
    }

    private static OrderDto MapToOrderDto(OrderAggregate order)
    {
        return new OrderDto
        {
            Id = order.Id,
            MerchantId = order.MerchantId,
            ExternalOrderId = order.ExternalOrderId,
            Amount = order.Amount,
            Currency = order.Currency,
            Status = order.Status.ToString(),
            Description = order.Description,
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt,
            CustomerInfo = null, // Exclude for search performance
            OrderItems = new List<OrderItemDto>(),
            Metadata = order.Metadata
        };
    }
}

/// <summary>
/// Specification pattern implementation for order search
/// </summary>
public class OrderSearchSpecification : Specification<OrderAggregate>
{
    private readonly SearchOrdersQuery _searchQuery;

    public OrderSearchSpecification(SearchOrdersQuery searchQuery)
    {
        _searchQuery = searchQuery ?? throw new ArgumentNullException(nameof(searchQuery));
    }

    public override Expression<Func<OrderAggregate, bool>> ToExpression()
    {
        var parameter = Expression.Parameter(typeof(OrderAggregate), "order");
        Expression? predicate = null;

        // Merchant ID filter
        if (_searchQuery.MerchantId.HasValue)
        {
            var merchantIdProperty = Expression.Property(parameter, nameof(OrderAggregate.MerchantId));
            var merchantIdConstant = Expression.Constant(_searchQuery.MerchantId.Value);
            var merchantIdEquals = Expression.Equal(merchantIdProperty, merchantIdConstant);
            predicate = CombineWithAnd(predicate, merchantIdEquals);
        }

        // Status filter
        if (!string.IsNullOrEmpty(_searchQuery.Status) && 
            Enum.TryParse<OrderStatus>(_searchQuery.Status, true, out var status))
        {
            var statusProperty = Expression.Property(parameter, nameof(OrderAggregate.Status));
            var statusConstant = Expression.Constant(status);
            var statusEquals = Expression.Equal(statusProperty, statusConstant);
            predicate = CombineWithAnd(predicate, statusEquals);
        }

        // Date range filters
        if (_searchQuery.StartDate.HasValue)
        {
            var createdAtProperty = Expression.Property(parameter, nameof(OrderAggregate.CreatedAt));
            var startDateConstant = Expression.Constant(_searchQuery.StartDate.Value);
            var startDateGreaterEqual = Expression.GreaterThanOrEqual(createdAtProperty, startDateConstant);
            predicate = CombineWithAnd(predicate, startDateGreaterEqual);
        }

        if (_searchQuery.EndDate.HasValue)
        {
            var createdAtProperty = Expression.Property(parameter, nameof(OrderAggregate.CreatedAt));
            var endDateConstant = Expression.Constant(_searchQuery.EndDate.Value);
            var endDateLessEqual = Expression.LessThanOrEqual(createdAtProperty, endDateConstant);
            predicate = CombineWithAnd(predicate, endDateLessEqual);
        }

        // Amount range filters
        if (_searchQuery.MinAmount.HasValue)
        {
            var amountProperty = Expression.Property(parameter, nameof(OrderAggregate.Amount));
            var minAmountConstant = Expression.Constant(_searchQuery.MinAmount.Value);
            var minAmountGreaterEqual = Expression.GreaterThanOrEqual(amountProperty, minAmountConstant);
            predicate = CombineWithAnd(predicate, minAmountGreaterEqual);
        }

        if (_searchQuery.MaxAmount.HasValue)
        {
            var amountProperty = Expression.Property(parameter, nameof(OrderAggregate.Amount));
            var maxAmountConstant = Expression.Constant(_searchQuery.MaxAmount.Value);
            var maxAmountLessEqual = Expression.LessThanOrEqual(amountProperty, maxAmountConstant);
            predicate = CombineWithAnd(predicate, maxAmountLessEqual);
        }

        // Currency filter
        if (!string.IsNullOrEmpty(_searchQuery.Currency))
        {
            var currencyProperty = Expression.Property(parameter, nameof(OrderAggregate.Currency));
            var currencyConstant = Expression.Constant(_searchQuery.Currency);
            var currencyEquals = Expression.Equal(currencyProperty, currencyConstant);
            predicate = CombineWithAnd(predicate, currencyEquals);
        }

        // External Order ID filter
        if (!string.IsNullOrEmpty(_searchQuery.ExternalOrderId))
        {
            var externalIdProperty = Expression.Property(parameter, nameof(OrderAggregate.ExternalOrderId));
            var externalIdConstant = Expression.Constant(_searchQuery.ExternalOrderId);
            var externalIdEquals = Expression.Equal(externalIdProperty, externalIdConstant);
            predicate = CombineWithAnd(predicate, externalIdEquals);
        }

        // If no filters applied, return all
        predicate ??= Expression.Constant(true);

        return Expression.Lambda<Func<OrderAggregate, bool>>(predicate, parameter);
    }

    private static Expression? CombineWithAnd(Expression? left, Expression right)
    {
        return left == null ? right : Expression.AndAlso(left, right);
    }
}

// DTOs and placeholder types
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

public class OrderAnalyticsDto
{
    public Guid? MerchantId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal TotalOrderValue { get; set; }
    public int TotalOrderCount { get; set; }
    public decimal AverageOrderValue { get; set; }
    public decimal CompletionRate { get; set; }
    public Dictionary<string, int> OrderStatusDistribution { get; set; } = new();
}
