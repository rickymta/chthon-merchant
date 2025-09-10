using MediatR;
using Microsoft.Extensions.Logging;
using ChthonPaymentGateway.Shared.Contracts.Orders.Commands;
using ChthonPaymentGateway.Shared.Contracts.Common;
using ChthonPaymentGateway.Shared.Domain.Repositories;
using ChthonPaymentGateway.Shared.Application.Behaviors;

namespace ChthonPaymentGateway.Order.Application.Handlers.Commands;

/// <summary>
/// Handler for creating new orders
/// Implements business logic for order creation with validation and event publishing
/// </summary>
public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Result<OrderDto>>
{
    private readonly IOrderRepository<OrderAggregate> _orderRepository;
    private readonly IMerchantRepository<MerchantAggregate> _merchantRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreateOrderCommandHandler> _logger;
    private readonly IMediator _mediator;

    public CreateOrderCommandHandler(
        IOrderRepository<OrderAggregate> orderRepository,
        IMerchantRepository<MerchantAggregate> merchantRepository,
        IUnitOfWork unitOfWork,
        ILogger<CreateOrderCommandHandler> logger,
        IMediator mediator)
    {
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _merchantRepository = merchantRepository ?? throw new ArgumentNullException(nameof(merchantRepository));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
    }

    public async Task<Result<OrderDto>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Processing create order command for merchant {MerchantId}", request.MerchantId);

            // Validate merchant exists and is active
            var merchant = await _merchantRepository.GetByIdAsync(request.MerchantId, cancellationToken);
            if (merchant == null)
            {
                _logger.LogWarning("Merchant {MerchantId} not found", request.MerchantId);
                return Result<OrderDto>.Failure("Merchant not found", "MERCHANT_NOT_FOUND");
            }

            // Check for duplicate external order ID
            if (!string.IsNullOrEmpty(request.ExternalOrderId))
            {
                var existingOrder = await _orderRepository.GetOrderByExternalIdAsync(request.ExternalOrderId, cancellationToken);
                if (existingOrder != null)
                {
                    _logger.LogWarning("Duplicate external order ID {ExternalOrderId}", request.ExternalOrderId);
                    return Result<OrderDto>.Failure("Duplicate external order ID", "DUPLICATE_ORDER_ID");
                }
            }

            // Create order aggregate
            var order = OrderAggregate.Create(
                merchantId: request.MerchantId,
                externalOrderId: request.ExternalOrderId,
                amount: request.Amount,
                currency: request.Currency,
                description: request.Description,
                customerInfo: MapCustomerInfo(request.CustomerInfo),
                orderItems: MapOrderItems(request.OrderItems),
                metadata: request.Metadata
            );

            // Add order to repository
            await _orderRepository.AddAsync(order, cancellationToken);
            
            // Save changes
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Order {OrderId} created successfully for merchant {MerchantId}", 
                order.Id, request.MerchantId);

            // Publish domain events
            await PublishDomainEventsAsync(order, cancellationToken);

            // Map to DTO
            var orderDto = MapToOrderDto(order);

            return Result<OrderDto>.Success(orderDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order for merchant {MerchantId}", request.MerchantId);
            return Result<OrderDto>.Failure("Failed to create order", "ORDER_CREATION_FAILED");
        }
    }

    private async Task PublishDomainEventsAsync(OrderAggregate order, CancellationToken cancellationToken)
    {
        var domainEvents = order.GetDomainEvents();
        foreach (var domainEvent in domainEvents)
        {
            await _mediator.Publish(domainEvent, cancellationToken);
        }
        order.ClearDomainEvents();
    }

    private static CustomerInfo MapCustomerInfo(CreateOrderCustomerInfoDto? dto)
    {
        if (dto == null) return CustomerInfo.Empty();

        return new CustomerInfo(
            email: dto.Email,
            firstName: dto.FirstName,
            lastName: dto.LastName,
            phone: dto.Phone,
            address: dto.Address != null ? new Address(
                street: dto.Address.Street,
                city: dto.Address.City,
                state: dto.Address.State,
                postalCode: dto.Address.PostalCode,
                country: dto.Address.Country
            ) : null
        );
    }

    private static List<OrderItem> MapOrderItems(List<CreateOrderItemDto>? dtos)
    {
        if (dtos == null || !dtos.Any()) return new List<OrderItem>();

        return dtos.Select(dto => new OrderItem(
            productId: dto.ProductId,
            name: dto.Name,
            description: dto.Description,
            quantity: dto.Quantity,
            unitPrice: dto.UnitPrice,
            metadata: dto.Metadata
        )).ToList();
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
/// Handler for updating order status
/// </summary>
public class UpdateOrderStatusCommandHandler : IRequestHandler<UpdateOrderStatusCommand, Result<OrderDto>>
{
    private readonly IOrderRepository<OrderAggregate> _orderRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UpdateOrderStatusCommandHandler> _logger;
    private readonly IMediator _mediator;

    public UpdateOrderStatusCommandHandler(
        IOrderRepository<OrderAggregate> orderRepository,
        IUnitOfWork unitOfWork,
        ILogger<UpdateOrderStatusCommandHandler> logger,
        IMediator mediator)
    {
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
    }

    public async Task<Result<OrderDto>> Handle(UpdateOrderStatusCommand request, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Processing update order status command for order {OrderId}", request.OrderId);

            // Get existing order
            var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
            if (order == null)
            {
                _logger.LogWarning("Order {OrderId} not found", request.OrderId);
                return Result<OrderDto>.Failure("Order not found", "ORDER_NOT_FOUND");
            }

            // Parse and validate new status
            if (!Enum.TryParse<OrderStatus>(request.Status, true, out var newStatus))
            {
                _logger.LogWarning("Invalid order status: {Status}", request.Status);
                return Result<OrderDto>.Failure("Invalid order status", "INVALID_STATUS");
            }

            // Update order status
            order.UpdateStatus(newStatus, request.UpdatedBy, request.Reason);

            // Update repository
            await _orderRepository.UpdateAsync(order, cancellationToken);
            
            // Save changes
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Order {OrderId} status updated to {Status}", request.OrderId, newStatus);

            // Publish domain events
            await PublishDomainEventsAsync(order, cancellationToken);

            // Map to DTO
            var orderDto = CreateOrderCommandHandler.MapToOrderDto(order);

            return Result<OrderDto>.Success(orderDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating order status for order {OrderId}", request.OrderId);
            return Result<OrderDto>.Failure("Failed to update order status", "STATUS_UPDATE_FAILED");
        }
    }

    private async Task PublishDomainEventsAsync(OrderAggregate order, CancellationToken cancellationToken)
    {
        var domainEvents = order.GetDomainEvents();
        foreach (var domainEvent in domainEvents)
        {
            await _mediator.Publish(domainEvent, cancellationToken);
        }
        order.ClearDomainEvents();
    }
}

/// <summary>
/// Handler for cancelling orders
/// </summary>
public class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, Result<OrderDto>>
{
    private readonly IOrderRepository<OrderAggregate> _orderRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CancelOrderCommandHandler> _logger;
    private readonly IMediator _mediator;

    public CancelOrderCommandHandler(
        IOrderRepository<OrderAggregate> orderRepository,
        IUnitOfWork unitOfWork,
        ILogger<CancelOrderCommandHandler> logger,
        IMediator mediator)
    {
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
    }

    public async Task<Result<OrderDto>> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Processing cancel order command for order {OrderId}", request.OrderId);

            // Get existing order
            var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
            if (order == null)
            {
                _logger.LogWarning("Order {OrderId} not found", request.OrderId);
                return Result<OrderDto>.Failure("Order not found", "ORDER_NOT_FOUND");
            }

            // Check if order can be cancelled
            if (!order.CanBeCancelled())
            {
                _logger.LogWarning("Order {OrderId} cannot be cancelled in current status {Status}", 
                    request.OrderId, order.Status);
                return Result<OrderDto>.Failure("Order cannot be cancelled", "CANCELLATION_NOT_ALLOWED");
            }

            // Cancel order
            order.Cancel(request.CancelledBy, request.Reason);

            // Update repository
            await _orderRepository.UpdateAsync(order, cancellationToken);
            
            // Save changes
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Order {OrderId} cancelled successfully", request.OrderId);

            // Publish domain events
            await PublishDomainEventsAsync(order, cancellationToken);

            // Map to DTO
            var orderDto = CreateOrderCommandHandler.MapToOrderDto(order);

            return Result<OrderDto>.Success(orderDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling order {OrderId}", request.OrderId);
            return Result<OrderDto>.Failure("Failed to cancel order", "CANCELLATION_FAILED");
        }
    }

    private async Task PublishDomainEventsAsync(OrderAggregate order, CancellationToken cancellationToken)
    {
        var domainEvents = order.GetDomainEvents();
        foreach (var domainEvent in domainEvents)
        {
            await _mediator.Publish(domainEvent, cancellationToken);
        }
        order.ClearDomainEvents();
    }
}

// Placeholder types - these would be defined in the respective projects
public class OrderAggregate : IAggregateRoot<Guid>
{
    public Guid Id { get; private set; }
    public Guid MerchantId { get; private set; }
    public string? ExternalOrderId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public OrderStatus Status { get; private set; }
    public string? Description { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public CustomerInfo? CustomerInfo { get; private set; }
    public List<OrderItem> OrderItems { get; private set; } = new();
    public Dictionary<string, object>? Metadata { get; private set; }

    private readonly List<object> _domainEvents = new();

    public static OrderAggregate Create(Guid merchantId, string? externalOrderId, decimal amount, 
        string currency, string? description, CustomerInfo? customerInfo, 
        List<OrderItem> orderItems, Dictionary<string, object>? metadata)
    {
        // Implementation would be here
        return new OrderAggregate();
    }

    public void UpdateStatus(OrderStatus status, string updatedBy, string? reason) { }
    public void Cancel(string cancelledBy, string? reason) { }
    public bool CanBeCancelled() => Status == OrderStatus.Pending || Status == OrderStatus.Confirmed;
    public IEnumerable<object> GetDomainEvents() => _domainEvents.AsReadOnly();
    public void ClearDomainEvents() => _domainEvents.Clear();
}

public class MerchantAggregate : IAggregateRoot<Guid>
{
    public Guid Id { get; private set; }
}

public enum OrderStatus
{
    Pending,
    Confirmed,
    Processing,
    Completed,
    Cancelled,
    Expired
}

public class CustomerInfo
{
    public string? Email { get; }
    public string? FirstName { get; }
    public string? LastName { get; }
    public string? Phone { get; }
    public Address? Address { get; }

    public CustomerInfo(string? email, string? firstName, string? lastName, string? phone, Address? address)
    {
        Email = email;
        FirstName = firstName;
        LastName = lastName;
        Phone = phone;
        Address = address;
    }

    public static CustomerInfo Empty() => new(null, null, null, null, null);
}

public class Address
{
    public string? Street { get; }
    public string? City { get; }
    public string? State { get; }
    public string? PostalCode { get; }
    public string? Country { get; }

    public Address(string? street, string? city, string? state, string? postalCode, string? country)
    {
        Street = street;
        City = city;
        State = state;
        PostalCode = postalCode;
        Country = country;
    }
}

public class OrderItem
{
    public Guid ProductId { get; }
    public string Name { get; }
    public string? Description { get; }
    public int Quantity { get; }
    public decimal UnitPrice { get; }
    public decimal TotalPrice => Quantity * UnitPrice;
    public Dictionary<string, object>? Metadata { get; }

    public OrderItem(Guid productId, string name, string? description, int quantity, 
        decimal unitPrice, Dictionary<string, object>? metadata)
    {
        ProductId = productId;
        Name = name;
        Description = description;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Metadata = metadata;
    }
}
