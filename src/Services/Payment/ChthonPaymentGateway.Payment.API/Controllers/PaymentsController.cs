using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using MediatR;
using Swashbuckle.AspNetCore.Annotations;
using ChthonPaymentGateway.Shared.Contracts.Payments.Commands;
using ChthonPaymentGateway.Shared.Contracts.Payments.Queries;
using ChthonPaymentGateway.Shared.Contracts.Common;
using System.ComponentModel.DataAnnotations;

namespace ChthonPaymentGateway.Payment.API.Controllers;

/// <summary>
/// Payments processing API controller
/// Provides endpoints for payment processing, refunds, and payment management
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
public class PaymentsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(IMediator mediator, ILogger<PaymentsController> logger)
    {
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Processes a payment for an order
    /// </summary>
    /// <param name="request">Payment processing request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Payment processing result</returns>
    [HttpPost]
    [SwaggerOperation(
        Summary = "Process payment",
        Description = "Processes a payment for an order using the specified payment method and instrument.",
        OperationId = "ProcessPayment",
        Tags = new[] { "Payments" }
    )]
    [ProducesResponseType(typeof(ApiResponse<PaymentDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status402PaymentRequired)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ProcessPayment(
        [FromBody] ProcessPaymentCommand request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Processing payment for order {OrderId} with amount {Amount} {Currency}",
                request.OrderId, request.Amount, request.Currency);

            var result = await _mediator.Send(request, cancellationToken);

            if (result.IsSuccess)
            {
                var statusCode = result.Data?.Status?.ToLower() switch
                {
                    "completed" => StatusCodes.Status201Created,
                    "processing" => StatusCodes.Status202Accepted,
                    "failed" => StatusCodes.Status402PaymentRequired,
                    _ => StatusCodes.Status200OK
                };

                var response = new ApiResponse<PaymentDto>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Payment processed successfully"
                };

                if (statusCode == StatusCodes.Status201Created)
                {
                    return CreatedAtAction(
                        nameof(GetPaymentById),
                        new { id = result.Data!.Id },
                        response);
                }

                return StatusCode(statusCode, response);
            }

            var errorStatusCode = result.ErrorCode switch
            {
                "ORDER_NOT_FOUND" => StatusCodes.Status404NotFound,
                "ORDER_NOT_PAYABLE" => StatusCodes.Status409Conflict,
                "ORDER_ALREADY_PAID" => StatusCodes.Status409Conflict,
                "MERCHANT_INACTIVE" => StatusCodes.Status403Forbidden,
                _ => StatusCodes.Status402PaymentRequired
            };

            return StatusCode(errorStatusCode, new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Payment processing failed",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning(ex, "Validation error processing payment");
            return BadRequest(new ErrorResponse
            {
                Message = ex.Message,
                ErrorCode = "VALIDATION_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing payment for order {OrderId}", request.OrderId);
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }

    /// <summary>
    /// Gets a payment by ID
    /// </summary>
    /// <param name="id">Payment ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Payment details</returns>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(
        Summary = "Get payment by ID",
        Description = "Retrieves detailed information about a specific payment.",
        OperationId = "GetPaymentById",
        Tags = new[] { "Payments" }
    )]
    [ProducesResponseType(typeof(ApiResponse<PaymentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPaymentById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = new GetPaymentByIdQuery { PaymentId = id };
            var result = await _mediator.Send(query, cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(new ApiResponse<PaymentDto>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Payment retrieved successfully"
                });
            }

            return NotFound(new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Payment not found",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving payment {PaymentId}", id);
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }

    /// <summary>
    /// Gets payments for a specific order
    /// </summary>
    /// <param name="orderId">Order ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of payments for the order</returns>
    [HttpGet("order/{orderId:guid}")]
    [SwaggerOperation(
        Summary = "Get payments by order ID",
        Description = "Retrieves all payments associated with a specific order.",
        OperationId = "GetPaymentsByOrderId",
        Tags = new[] { "Payments" }
    )]
    [ProducesResponseType(typeof(ApiResponse<List<PaymentDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaymentsByOrderId(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = new GetPaymentsByOrderIdQuery { OrderId = orderId };
            var result = await _mediator.Send(query, cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(new ApiResponse<List<PaymentDto>>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Payments retrieved successfully"
                });
            }

            return BadRequest(new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Failed to retrieve payments",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving payments for order {OrderId}", orderId);
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }

    /// <summary>
    /// Gets payments for a specific merchant with pagination
    /// </summary>
    /// <param name="merchantId">Merchant ID</param>
    /// <param name="pageNumber">Page number (default: 1)</param>
    /// <param name="pageSize">Page size (default: 20, max: 100)</param>
    /// <param name="status">Filter by payment status</param>
    /// <param name="method">Filter by payment method</param>
    /// <param name="startDate">Filter payments created after this date</param>
    /// <param name="endDate">Filter payments created before this date</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated list of payments</returns>
    [HttpGet("merchant/{merchantId:guid}")]
    [SwaggerOperation(
        Summary = "Get payments by merchant",
        Description = "Retrieves paginated payments for a specific merchant with optional filtering.",
        OperationId = "GetPaymentsByMerchant",
        Tags = new[] { "Payments" }
    )]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PaymentDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaymentsByMerchant(
        Guid merchantId,
        [FromQuery] int pageNumber = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] string? method = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = new GetPaymentsByMerchantQuery
            {
                MerchantId = merchantId,
                PageNumber = Math.Max(1, pageNumber),
                PageSize = Math.Min(100, Math.Max(1, pageSize)),
                Status = status,
                Method = method,
                StartDate = startDate,
                EndDate = endDate
            };

            var result = await _mediator.Send(query, cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(new ApiResponse<PagedResult<PaymentDto>>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Payments retrieved successfully"
                });
            }

            return BadRequest(new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Failed to retrieve payments",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving payments for merchant {MerchantId}", merchantId);
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }

    /// <summary>
    /// Processes a refund for a payment
    /// </summary>
    /// <param name="id">Payment ID</param>
    /// <param name="request">Refund request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Refund processing result</returns>
    [HttpPost("{id:guid}/refund")]
    [SwaggerOperation(
        Summary = "Process refund",
        Description = "Processes a full or partial refund for an existing payment.",
        OperationId = "ProcessRefund",
        Tags = new[] { "Payments", "Refunds" }
    )]
    [ProducesResponseType(typeof(ApiResponse<RefundDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ProcessRefund(
        Guid id,
        [FromBody] ProcessRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var command = new RefundPaymentCommand
            {
                PaymentId = id,
                Amount = request.Amount,
                Reason = request.Reason,
                RefundedBy = request.RefundedBy,
                Metadata = request.Metadata
            };

            var result = await _mediator.Send(command, cancellationToken);

            if (result.IsSuccess)
            {
                var response = new ApiResponse<RefundDto>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Refund processed successfully"
                };

                return CreatedAtAction(
                    nameof(GetRefundById),
                    new { id = result.Data!.Id },
                    response);
            }

            var errorStatusCode = result.ErrorCode switch
            {
                "PAYMENT_NOT_FOUND" => StatusCodes.Status404NotFound,
                "PAYMENT_NOT_REFUNDABLE" => StatusCodes.Status400BadRequest,
                "INSUFFICIENT_REFUND_AMOUNT" => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status400BadRequest
            };

            return StatusCode(errorStatusCode, new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Refund processing failed",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning(ex, "Validation error processing refund");
            return BadRequest(new ErrorResponse
            {
                Message = ex.Message,
                ErrorCode = "VALIDATION_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing refund for payment {PaymentId}", id);
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }

    /// <summary>
    /// Gets a refund by ID
    /// </summary>
    /// <param name="id">Refund ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Refund details</returns>
    [HttpGet("refunds/{id:guid}")]
    [SwaggerOperation(
        Summary = "Get refund by ID",
        Description = "Retrieves detailed information about a specific refund.",
        OperationId = "GetRefundById",
        Tags = new[] { "Refunds" }
    )]
    [ProducesResponseType(typeof(ApiResponse<RefundDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRefundById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = new GetRefundByIdQuery { RefundId = id };
            var result = await _mediator.Send(query, cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(new ApiResponse<RefundDto>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Refund retrieved successfully"
                });
            }

            return NotFound(new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Refund not found",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving refund {RefundId}", id);
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }

    /// <summary>
    /// Gets refunds for a specific payment
    /// </summary>
    /// <param name="paymentId">Payment ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of refunds for the payment</returns>
    [HttpGet("{paymentId:guid}/refunds")]
    [SwaggerOperation(
        Summary = "Get refunds by payment ID",
        Description = "Retrieves all refunds associated with a specific payment.",
        OperationId = "GetRefundsByPaymentId",
        Tags = new[] { "Refunds" }
    )]
    [ProducesResponseType(typeof(ApiResponse<List<RefundDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRefundsByPaymentId(
        Guid paymentId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = new GetRefundsByPaymentIdQuery { PaymentId = paymentId };
            var result = await _mediator.Send(query, cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(new ApiResponse<List<RefundDto>>
                {
                    Data = result.Data,
                    Success = true,
                    Message = "Refunds retrieved successfully"
                });
            }

            return BadRequest(new ErrorResponse
            {
                Message = result.ErrorMessage ?? "Failed to retrieve refunds",
                ErrorCode = result.ErrorCode,
                Timestamp = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving refunds for payment {PaymentId}", paymentId);
            return StatusCode(500, new ErrorResponse
            {
                Message = "Internal server error",
                ErrorCode = "INTERNAL_ERROR",
                Timestamp = DateTimeOffset.UtcNow
            });
        }
    }

    /// <summary>
    /// Gets payment analytics for a merchant
    /// </summary>
    /// <param name="merchantId">Merchant ID</param>
    /// <param name="startDate">Start date for analytics period</param>
    /// <param name="endDate">End date for analytics period</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Payment analytics data</returns>
    [HttpGet("merchant/{merchantId:guid}/analytics")]
    [SwaggerOperation(
        Summary = "Get payment analytics",
        Description = "Retrieves analytical data for payments within a specified date range.",
        OperationId = "GetPaymentAnalytics",
        Tags = new[] { "Payments", "Analytics" }
    )]
    [ProducesResponseType(typeof(ApiResponse<PaymentAnalyticsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaymentAnalytics(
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

            var query = new GetPaymentAnalyticsQuery
            {
                MerchantId = merchantId,
                StartDate = startDate,
                EndDate = endDate
            };

            var result = await _mediator.Send(query, cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(new ApiResponse<PaymentAnalyticsDto>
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
            _logger.LogError(ex, "Error retrieving payment analytics for merchant {MerchantId}", merchantId);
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
/// Request DTOs for Payment API endpoints
/// </summary>
public class ProcessRefundRequest
{
    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Refund amount must be greater than 0")]
    public decimal Amount { get; set; }
    
    public string? Reason { get; set; }
    
    [Required]
    public string RefundedBy { get; set; } = string.Empty;
    
    public Dictionary<string, object>? Metadata { get; set; }
}

/// <summary>
/// Analytics DTO for payment data
/// </summary>
public class PaymentAnalyticsDto
{
    public Guid? MerchantId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal TotalPaymentVolume { get; set; }
    public int TotalPaymentCount { get; set; }
    public decimal AveragePaymentAmount { get; set; }
    public decimal SuccessfulPaymentRate { get; set; }
    public Dictionary<string, int> PaymentStatusDistribution { get; set; } = new();
    public Dictionary<string, decimal> PaymentVolumeByMethod { get; set; } = new();
    public decimal TotalRefundAmount { get; set; }
    public int TotalRefundCount { get; set; }
    public decimal RefundRate { get; set; }
}
