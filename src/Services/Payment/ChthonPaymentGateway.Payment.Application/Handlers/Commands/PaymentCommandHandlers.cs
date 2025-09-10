using MediatR;
using Microsoft.Extensions.Logging;
using ChthonPaymentGateway.Shared.Contracts.Payments.Commands;
using ChthonPaymentGateway.Shared.Contracts.Common;
using ChthonPaymentGateway.Shared.Domain.Repositories;
using ChthonPaymentGateway.Shared.Application.Behaviors;

namespace ChthonPaymentGateway.Payment.Application.Handlers.Commands;

/// <summary>
/// Handler for processing payment requests
/// Implements payment processing logic with gateway integration
/// </summary>
public class ProcessPaymentCommandHandler : IRequestHandler<ProcessPaymentCommand, Result<PaymentDto>>, ITransactionalCommand
{
    private readonly IPaymentRepository<PaymentAggregate> _paymentRepository;
    private readonly IOrderRepository<OrderAggregate> _orderRepository;
    private readonly IMerchantRepository<MerchantAggregate> _merchantRepository;
    private readonly IPaymentGatewayService _paymentGatewayService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ProcessPaymentCommandHandler> _logger;
    private readonly IMediator _mediator;

    public ProcessPaymentCommandHandler(
        IPaymentRepository<PaymentAggregate> paymentRepository,
        IOrderRepository<OrderAggregate> orderRepository,
        IMerchantRepository<MerchantAggregate> merchantRepository,
        IPaymentGatewayService paymentGatewayService,
        IUnitOfWork unitOfWork,
        ILogger<ProcessPaymentCommandHandler> logger,
        IMediator mediator)
    {
        _paymentRepository = paymentRepository ?? throw new ArgumentNullException(nameof(paymentRepository));
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _merchantRepository = merchantRepository ?? throw new ArgumentNullException(nameof(merchantRepository));
        _paymentGatewayService = paymentGatewayService ?? throw new ArgumentNullException(nameof(paymentGatewayService));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
    }

    public async Task<Result<PaymentDto>> Handle(ProcessPaymentCommand request, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Processing payment for order {OrderId} with amount {Amount} {Currency}",
                request.OrderId, request.Amount, request.Currency);

            // Validate order exists and is in payable state
            var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
            if (order == null)
            {
                _logger.LogWarning("Order {OrderId} not found", request.OrderId);
                return Result<PaymentDto>.Failure("Order not found", "ORDER_NOT_FOUND");
            }

            if (!order.CanBeProcessedForPayment())
            {
                _logger.LogWarning("Order {OrderId} is not in payable state: {Status}", request.OrderId, order.Status);
                return Result<PaymentDto>.Failure("Order is not payable", "ORDER_NOT_PAYABLE");
            }

            // Validate merchant
            var merchant = await _merchantRepository.GetByIdAsync(order.MerchantId, cancellationToken);
            if (merchant == null || !merchant.IsActive)
            {
                _logger.LogWarning("Merchant {MerchantId} not found or inactive", order.MerchantId);
                return Result<PaymentDto>.Failure("Merchant not active", "MERCHANT_INACTIVE");
            }

            // Check for duplicate payment attempts
            var existingPayments = await _paymentRepository.GetPaymentsByOrderIdAsync(request.OrderId, cancellationToken);
            var successfulPayment = existingPayments.FirstOrDefault(p => p.Status == PaymentStatus.Completed);
            if (successfulPayment != null)
            {
                _logger.LogWarning("Order {OrderId} already has a successful payment {PaymentId}", 
                    request.OrderId, successfulPayment.Id);
                return Result<PaymentDto>.Failure("Order already paid", "ORDER_ALREADY_PAID");
            }

            // Create payment aggregate
            var payment = PaymentAggregate.Create(
                orderId: request.OrderId,
                merchantId: order.MerchantId,
                amount: request.Amount,
                currency: request.Currency,
                paymentMethod: ParsePaymentMethod(request.PaymentMethod),
                paymentInstrument: MapPaymentInstrument(request.PaymentInstrument),
                customerInfo: order.CustomerInfo,
                metadata: request.Metadata
            );

            // Add payment to repository
            await _paymentRepository.AddAsync(payment, cancellationToken);

            // Process payment through gateway
            var gatewayRequest = CreateGatewayRequest(payment, merchant);
            var gatewayResponse = await _paymentGatewayService.ProcessPaymentAsync(gatewayRequest, cancellationToken);

            // Update payment based on gateway response
            payment.ProcessGatewayResponse(gatewayResponse);

            // Update payment in repository
            await _paymentRepository.UpdateAsync(payment, cancellationToken);

            // If payment successful, update order status
            if (payment.Status == PaymentStatus.Completed)
            {
                order.MarkAsPaid(payment.Id);
                await _orderRepository.UpdateAsync(order, cancellationToken);
            }

            // Save changes
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Payment {PaymentId} processed with status {Status} for order {OrderId}",
                payment.Id, payment.Status, request.OrderId);

            // Publish domain events
            await PublishDomainEventsAsync(payment, cancellationToken);
            await PublishDomainEventsAsync(order, cancellationToken);

            // Map to DTO
            var paymentDto = MapToPaymentDto(payment);

            return Result<PaymentDto>.Success(paymentDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing payment for order {OrderId}", request.OrderId);
            return Result<PaymentDto>.Failure("Payment processing failed", "PAYMENT_FAILED");
        }
    }

    private async Task PublishDomainEventsAsync(dynamic aggregate, CancellationToken cancellationToken)
    {
        var domainEvents = aggregate.GetDomainEvents();
        foreach (var domainEvent in domainEvents)
        {
            await _mediator.Publish(domainEvent, cancellationToken);
        }
        aggregate.ClearDomainEvents();
    }

    private static PaymentMethod ParsePaymentMethod(string paymentMethodString)
    {
        return Enum.TryParse<PaymentMethod>(paymentMethodString, true, out var method) 
            ? method 
            : PaymentMethod.CreditCard;
    }

    private static PaymentInstrument MapPaymentInstrument(ProcessPaymentInstrumentDto dto)
    {
        return new PaymentInstrument(
            type: dto.Type,
            cardNumber: dto.CardNumber,
            expiryMonth: dto.ExpiryMonth,
            expiryYear: dto.ExpiryYear,
            cvv: dto.CVV,
            cardholderName: dto.CardholderName,
            billingAddress: dto.BillingAddress != null ? new Address(
                street: dto.BillingAddress.Street,
                city: dto.BillingAddress.City,
                state: dto.BillingAddress.State,
                postalCode: dto.BillingAddress.PostalCode,
                country: dto.BillingAddress.Country
            ) : null
        );
    }

    private static PaymentGatewayRequest CreateGatewayRequest(PaymentAggregate payment, MerchantAggregate merchant)
    {
        return new PaymentGatewayRequest
        {
            PaymentId = payment.Id,
            MerchantId = payment.MerchantId,
            Amount = payment.Amount,
            Currency = payment.Currency,
            PaymentMethod = payment.PaymentMethod,
            PaymentInstrument = payment.PaymentInstrument,
            CustomerInfo = payment.CustomerInfo,
            MerchantConfiguration = merchant.PaymentConfiguration
        };
    }

    private static PaymentDto MapToPaymentDto(PaymentAggregate payment)
    {
        return new PaymentDto
        {
            Id = payment.Id,
            OrderId = payment.OrderId,
            MerchantId = payment.MerchantId,
            Amount = payment.Amount,
            Currency = payment.Currency,
            Status = payment.Status.ToString(),
            PaymentMethod = payment.PaymentMethod.ToString(),
            TransactionId = payment.TransactionId,
            GatewayTransactionId = payment.GatewayTransactionId,
            CreatedAt = payment.CreatedAt,
            UpdatedAt = payment.UpdatedAt,
            ProcessedAt = payment.ProcessedAt,
            FailureReason = payment.FailureReason,
            Metadata = payment.Metadata
        };
    }
}

/// <summary>
/// Handler for refunding payments
/// </summary>
public class RefundPaymentCommandHandler : IRequestHandler<RefundPaymentCommand, Result<RefundDto>>, ITransactionalCommand
{
    private readonly IPaymentRepository<PaymentAggregate> _paymentRepository;
    private readonly IRefundRepository<RefundAggregate> _refundRepository;
    private readonly IPaymentGatewayService _paymentGatewayService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RefundPaymentCommandHandler> _logger;
    private readonly IMediator _mediator;

    public RefundPaymentCommandHandler(
        IPaymentRepository<PaymentAggregate> paymentRepository,
        IRefundRepository<RefundAggregate> refundRepository,
        IPaymentGatewayService paymentGatewayService,
        IUnitOfWork unitOfWork,
        ILogger<RefundPaymentCommandHandler> logger,
        IMediator mediator)
    {
        _paymentRepository = paymentRepository ?? throw new ArgumentNullException(nameof(paymentRepository));
        _refundRepository = refundRepository ?? throw new ArgumentNullException(nameof(refundRepository));
        _paymentGatewayService = paymentGatewayService ?? throw new ArgumentNullException(nameof(paymentGatewayService));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
    }

    public async Task<Result<RefundDto>> Handle(RefundPaymentCommand request, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Processing refund for payment {PaymentId} with amount {Amount}",
                request.PaymentId, request.Amount);

            // Validate payment exists and is refundable
            var payment = await _paymentRepository.GetByIdAsync(request.PaymentId, cancellationToken);
            if (payment == null)
            {
                _logger.LogWarning("Payment {PaymentId} not found", request.PaymentId);
                return Result<RefundDto>.Failure("Payment not found", "PAYMENT_NOT_FOUND");
            }

            if (!payment.CanBeRefunded())
            {
                _logger.LogWarning("Payment {PaymentId} cannot be refunded. Status: {Status}", 
                    request.PaymentId, payment.Status);
                return Result<RefundDto>.Failure("Payment cannot be refunded", "PAYMENT_NOT_REFUNDABLE");
            }

            // Validate refund amount
            var existingRefunds = await _refundRepository.GetRefundsByPaymentIdAsync(request.PaymentId, cancellationToken);
            var totalRefunded = existingRefunds.Where(r => r.Status == RefundStatus.Completed).Sum(r => r.Amount);
            var availableAmount = payment.Amount - totalRefunded;

            if (request.Amount > availableAmount)
            {
                _logger.LogWarning("Refund amount {Amount} exceeds available amount {AvailableAmount} for payment {PaymentId}",
                    request.Amount, availableAmount, request.PaymentId);
                return Result<RefundDto>.Failure("Refund amount exceeds available amount", "INSUFFICIENT_REFUND_AMOUNT");
            }

            // Create refund aggregate
            var refund = RefundAggregate.Create(
                paymentId: request.PaymentId,
                amount: request.Amount,
                reason: request.Reason,
                refundedBy: request.RefundedBy,
                metadata: request.Metadata
            );

            // Add refund to repository
            await _refundRepository.AddAsync(refund, cancellationToken);

            // Process refund through gateway
            var gatewayRequest = CreateRefundGatewayRequest(refund, payment);
            var gatewayResponse = await _paymentGatewayService.ProcessRefundAsync(gatewayRequest, cancellationToken);

            // Update refund based on gateway response
            refund.ProcessGatewayResponse(gatewayResponse);

            // Update refund in repository
            await _refundRepository.UpdateAsync(refund, cancellationToken);

            // Update payment refund status
            if (refund.Status == RefundStatus.Completed)
            {
                var newTotalRefunded = totalRefunded + refund.Amount;
                if (newTotalRefunded >= payment.Amount)
                {
                    payment.MarkAsFullyRefunded();
                }
                else
                {
                    payment.MarkAsPartiallyRefunded();
                }
                await _paymentRepository.UpdateAsync(payment, cancellationToken);
            }

            // Save changes
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Refund {RefundId} processed with status {Status} for payment {PaymentId}",
                refund.Id, refund.Status, request.PaymentId);

            // Publish domain events
            await PublishDomainEventsAsync(refund, cancellationToken);
            await PublishDomainEventsAsync(payment, cancellationToken);

            // Map to DTO
            var refundDto = MapToRefundDto(refund);

            return Result<RefundDto>.Success(refundDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing refund for payment {PaymentId}", request.PaymentId);
            return Result<RefundDto>.Failure("Refund processing failed", "REFUND_FAILED");
        }
    }

    private async Task PublishDomainEventsAsync(dynamic aggregate, CancellationToken cancellationToken)
    {
        var domainEvents = aggregate.GetDomainEvents();
        foreach (var domainEvent in domainEvents)
        {
            await _mediator.Publish(domainEvent, cancellationToken);
        }
        aggregate.ClearDomainEvents();
    }

    private static RefundGatewayRequest CreateRefundGatewayRequest(RefundAggregate refund, PaymentAggregate payment)
    {
        return new RefundGatewayRequest
        {
            RefundId = refund.Id,
            PaymentId = refund.PaymentId,
            OriginalTransactionId = payment.GatewayTransactionId,
            Amount = refund.Amount,
            Currency = payment.Currency,
            Reason = refund.Reason
        };
    }

    private static RefundDto MapToRefundDto(RefundAggregate refund)
    {
        return new RefundDto
        {
            Id = refund.Id,
            PaymentId = refund.PaymentId,
            Amount = refund.Amount,
            Status = refund.Status.ToString(),
            Reason = refund.Reason,
            RefundedBy = refund.RefundedBy,
            CreatedAt = refund.CreatedAt,
            UpdatedAt = refund.UpdatedAt,
            ProcessedAt = refund.ProcessedAt,
            GatewayRefundId = refund.GatewayRefundId,
            FailureReason = refund.FailureReason,
            Metadata = refund.Metadata
        };
    }
}

// Placeholder types and interfaces
public class PaymentAggregate : IAggregateRoot<Guid>
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid MerchantId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public PaymentStatus Status { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public PaymentInstrument PaymentInstrument { get; private set; } = null!;
    public CustomerInfo? CustomerInfo { get; private set; }
    public string? TransactionId { get; private set; }
    public string? GatewayTransactionId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public string? FailureReason { get; private set; }
    public Dictionary<string, object>? Metadata { get; private set; }

    private readonly List<object> _domainEvents = new();

    public static PaymentAggregate Create(Guid orderId, Guid merchantId, decimal amount, string currency,
        PaymentMethod paymentMethod, PaymentInstrument paymentInstrument, CustomerInfo? customerInfo,
        Dictionary<string, object>? metadata)
    {
        return new PaymentAggregate();
    }

    public void ProcessGatewayResponse(PaymentGatewayResponse response) { }
    public bool CanBeRefunded() => Status == PaymentStatus.Completed;
    public void MarkAsFullyRefunded() => Status = PaymentStatus.Refunded;
    public void MarkAsPartiallyRefunded() => Status = PaymentStatus.PartiallyRefunded;
    public IEnumerable<object> GetDomainEvents() => _domainEvents.AsReadOnly();
    public void ClearDomainEvents() => _domainEvents.Clear();
}

public class RefundAggregate : IAggregateRoot<Guid>
{
    public Guid Id { get; private set; }
    public Guid PaymentId { get; private set; }
    public decimal Amount { get; private set; }
    public RefundStatus Status { get; private set; }
    public string? Reason { get; private set; }
    public string? RefundedBy { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public string? GatewayRefundId { get; private set; }
    public string? FailureReason { get; private set; }
    public Dictionary<string, object>? Metadata { get; private set; }

    private readonly List<object> _domainEvents = new();

    public static RefundAggregate Create(Guid paymentId, decimal amount, string? reason, 
        string? refundedBy, Dictionary<string, object>? metadata)
    {
        return new RefundAggregate();
    }

    public void ProcessGatewayResponse(RefundGatewayResponse response) { }
    public IEnumerable<object> GetDomainEvents() => _domainEvents.AsReadOnly();
    public void ClearDomainEvents() => _domainEvents.Clear();
}

public enum PaymentStatus
{
    Pending, Processing, Completed, Failed, Cancelled, Refunded, PartiallyRefunded
}

public enum PaymentMethod
{
    CreditCard, DebitCard, BankTransfer, DigitalWallet, Cryptocurrency, BankAccount
}

public enum RefundStatus
{
    Pending, Processing, Completed, Failed, Cancelled
}

public class PaymentInstrument
{
    public string Type { get; }
    public string? CardNumber { get; }
    public int? ExpiryMonth { get; }
    public int? ExpiryYear { get; }
    public string? CVV { get; }
    public string? CardholderName { get; }
    public Address? BillingAddress { get; }

    public PaymentInstrument(string type, string? cardNumber, int? expiryMonth, int? expiryYear,
        string? cvv, string? cardholderName, Address? billingAddress)
    {
        Type = type;
        CardNumber = cardNumber;
        ExpiryMonth = expiryMonth;
        ExpiryYear = expiryYear;
        CVV = cvv;
        CardholderName = cardholderName;
        BillingAddress = billingAddress;
    }
}

public interface IPaymentGatewayService
{
    Task<PaymentGatewayResponse> ProcessPaymentAsync(PaymentGatewayRequest request, CancellationToken cancellationToken);
    Task<RefundGatewayResponse> ProcessRefundAsync(RefundGatewayRequest request, CancellationToken cancellationToken);
}

public interface IRefundRepository<T> : IRepository<T, Guid> where T : class, IAggregateRoot<Guid>
{
    Task<IEnumerable<T>> GetRefundsByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default);
}

public class PaymentGatewayRequest
{
    public Guid PaymentId { get; set; }
    public Guid MerchantId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentInstrument PaymentInstrument { get; set; } = null!;
    public CustomerInfo? CustomerInfo { get; set; }
    public object? MerchantConfiguration { get; set; }
}

public class PaymentGatewayResponse
{
    public bool IsSuccessful { get; set; }
    public string? TransactionId { get; set; }
    public string? FailureReason { get; set; }
}

public class RefundGatewayRequest
{
    public Guid RefundId { get; set; }
    public Guid PaymentId { get; set; }
    public string? OriginalTransactionId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string? Reason { get; set; }
}

public class RefundGatewayResponse
{
    public bool IsSuccessful { get; set; }
    public string? RefundId { get; set; }
    public string? FailureReason { get; set; }
}
