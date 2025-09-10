using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using MediatR;
using Swashbuckle.AspNetCore.Annotations;
using ChthonPaymentGateway.Shared.Contracts.Orders.Commands;
using ChthonPaymentGateway.Shared.Contracts.Orders.Queries;
using ChthonPaymentGateway.Shared.Contracts.Common;
using System.ComponentModel.DataAnnotations;

namespace ChthonPaymentGateway.Order.API.Controllers;

/// <summary>
/// Orders management API controller
/// Provides endpoints for order creation, management, and querying
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
public class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(IMediator mediator, ILogger<OrdersController> logger)
    {
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Creates a new order
    /// </summary>
    /// <param name="request">Order creation request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created order details</returns>
    [HttpPost]
    [SwaggerOperation(
        Summary = "Create new order",
        Description = "Creates a new order for the specified merchant with order items and customer information.",
        OperationId = "CreateOrder",
        Tags = new[] { "Orders" }
    )]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateOrder(
        [FromBody] CreateOrderCommand request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Creating order for merchant {MerchantId}", request.MerchantId);

            var result = await _mediator.Send(request, cancellationToken);

            if (result.IsSuccess)
            {
                var response = new ApiResponse<OrderDto>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Order created successfully"
                };

                return CreatedAtAction(
                    nameof(GetOrderById),
                    new { id = result.Data!.Id },
                    response);
            }

            return BadRequest(new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Failed to create order",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning(ex, "Validation error creating order");
            return BadRequest(new ErrorResponse
            {
                Message = ex.Message,
                ErrorCode = "VALIDATION_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order");
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }

    /// <summary>
    /// Gets an order by ID
    /// </summary>
    /// <param name="id">Order ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Order details</returns>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(
        Summary = "Get order by ID",
        Description = "Retrieves detailed information about a specific order.",
        OperationId = "GetOrderById",
        Tags = new[] { "Orders" }
    )]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrderById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = new GetOrderByIdQuery { OrderId = id };
            var result = await _mediator.Send(query, cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(new ApiResponse<OrderDto>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Order retrieved successfully"
                });
            }

            return NotFound(new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Order not found",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving order {OrderId}", id);
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }

    /// <summary>
    /// Gets orders for a specific merchant with pagination
    /// </summary>
    /// <param name="merchantId">Merchant ID</param>
    /// <param name="pageNumber">Page number (default: 1)</param>
    /// <param name="pageSize">Page size (default: 20, max: 100)</param>
    /// <param name="status">Filter by order status</param>
    /// <param name="startDate">Filter orders created after this date</param>
    /// <param name="endDate">Filter orders created before this date</param>
    /// <param name="sortDirection">Sort direction (asc/desc, default: desc)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated list of orders</returns>
    [HttpGet("merchant/{merchantId:guid}")]
    [SwaggerOperation(
        Summary = "Get orders by merchant",
        Description = "Retrieves paginated orders for a specific merchant with optional filtering.",
        OperationId = "GetOrdersByMerchant",
        Tags = new[] { "Orders" }
    )]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<OrderDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrdersByMerchant(
        Guid merchantId,
        [FromQuery] int pageNumber = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? sortDirection = "desc",
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = new GetOrdersByMerchantQuery
            {
                MerchantId = merchantId,
                PageNumber = Math.Max(1, pageNumber),
                PageSize = Math.Min(100, Math.Max(1, pageSize)),
                Status = status,
                StartDate = startDate,
                EndDate = endDate,
                SortDirection = sortDirection
            };

            var result = await _mediator.Send(query, cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(new ApiResponse<PagedResult<OrderDto>>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Orders retrieved successfully"
                });
            }

            return BadRequest(new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Failed to retrieve orders",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving orders for merchant {MerchantId}", merchantId);
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }

    /// <summary>
    /// Updates order status
    /// </summary>
    /// <param name="id">Order ID</param>
    /// <param name="request">Status update request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated order details</returns>
    [HttpPut("{id:guid}/status")]
    [SwaggerOperation(
        Summary = "Update order status",
        Description = "Updates the status of an existing order.",
        OperationId = "UpdateOrderStatus",
        Tags = new[] { "Orders" }
    )]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateOrderStatus(
        Guid id,
        [FromBody] UpdateOrderStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var command = new UpdateOrderStatusCommand
            {
                OrderId = id,
                Status = request.Status,
                UpdatedBy = request.UpdatedBy,
                Reason = request.Reason
            };

            var result = await _mediator.Send(command, cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(new ApiResponse<OrderDto>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Order status updated successfully"
                });
            }

            return BadRequest(new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Failed to update order status",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating status for order {OrderId}", id);
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }

    /// <summary>
    /// Cancels an order
    /// </summary>
    /// <param name="id">Order ID</param>
    /// <param name="request">Cancellation request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Cancelled order details</returns>
    [HttpPost("{id:guid}/cancel")]
    [SwaggerOperation(
        Summary = "Cancel order",
        Description = "Cancels an existing order if it's in a cancellable state.",
        OperationId = "CancelOrder",
        Tags = new[] { "Orders" }
    )]
    [ProducesResponseType(typeof(ApiResponse<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelOrder(
        Guid id,
        [FromBody] CancelOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var command = new CancelOrderCommand
            {
                OrderId = id,
                CancelledBy = request.CancelledBy,
                Reason = request.Reason
            };

            var result = await _mediator.Send(command, cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(new ApiResponse<OrderDto>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Order cancelled successfully"
                });
            }

            return BadRequest(new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Failed to cancel order",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling order {OrderId}", id);
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }

    /// <summary>
    /// Searches orders with advanced filtering
    /// </summary>
    /// <param name="request">Search criteria</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated search results</returns>
    [HttpPost("search")]
    [SwaggerOperation(
        Summary = "Search orders",
        Description = "Searches orders using advanced filtering criteria.",
        OperationId = "SearchOrders",
        Tags = new[] { "Orders" }
    )]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<OrderDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchOrders(
        [FromBody] SearchOrdersQuery request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Ensure valid pagination
            request.PageNumber = Math.Max(1, request.PageNumber);
            request.PageSize = Math.Min(100, Math.Max(1, request.PageSize));

            var result = await _mediator.Send(request, cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(new ApiResponse<PagedResult<OrderDto>>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Search completed successfully"
                });
            }

            return BadRequest(new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Search failed",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching orders");
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }

    /// <summary>
    /// Gets order analytics for a merchant
    /// </summary>
    /// <param name="merchantId">Merchant ID</param>
    /// <param name="startDate">Start date for analytics period</param>
    /// <param name="endDate">End date for analytics period</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Order analytics data</returns>
    [HttpGet("merchant/{merchantId:guid}/analytics")]
    [SwaggerOperation(
        Summary = "Get order analytics",
        Description = "Retrieves analytical data for orders within a specified date range.",
        OperationId = "GetOrderAnalytics",
        Tags = new[] { "Orders", "Analytics" }
    )]
    [ProducesResponseType(typeof(ApiResponse<OrderAnalyticsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrderAnalytics(
        Guid merchantId,
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validate date range
            if (startDate > endDate)
            {
                return BadRequest(new ErrorResponse
                {
                    Message = "Start date must be before end date",
                    ErrorCode = "INVALID_DATE_RANGE",
                    Timestamp = DateTimeOffset.UtcNow
                });
            }

            // Limit to reasonable date ranges (e.g., max 1 year)
            var maxRange = TimeSpan.FromDays(365);
            if (endDate - startDate > maxRange)
            {
                return BadRequest(new ErrorResponse
                {
                    Message = "Date range cannot exceed 365 days",
                    ErrorCode = "DATE_RANGE_TOO_LARGE",
                    Timestamp = DateTimeOffset.UtcNow
                });
            }

            var query = new GetOrderAnalyticsQuery
            {
                MerchantId = merchantId,
                StartDate = startDate,
                EndDate = endDate
            };

            var result = await _mediator.Send(query, cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(new ApiResponse<OrderAnalyticsDto>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Analytics retrieved successfully"
                });
            }

            return BadRequest(new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Failed to retrieve analytics",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving analytics for merchant {MerchantId}", merchantId);
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }
}

/// <summary>
/// Request DTOs for API endpoints
/// </summary>
public class UpdateOrderStatusRequest
{
    [Required]
    public string Status { get; set; } = string.Empty;
    
    [Required]
    public string UpdatedBy { get; set; } = string.Empty;
    
    public string? Reason { get; set; }
}

public class CancelOrderRequest
{
    [Required]
    public string CancelledBy { get; set; } = string.Empty;
    
    public string? Reason { get; set; }
}

/// <summary>
/// Common API response wrappers
/// </summary>
public class ApiResponse<T>
{
    public T? Data { get; set; }
    public bool Success { get; set; }
    public string? Message { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}

public class ErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public string? ErrorCode { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public Dictionary<string, string[]>? ValidationErrors { get; set; }
}
