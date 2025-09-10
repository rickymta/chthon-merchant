using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using ChthonPaymentGateway.IntegrationTests.Infrastructure;
using ChthonPaymentGateway.Shared.Contracts.Orders;
using ChthonPaymentGateway.Shared.Contracts.Payments;
using ChthonPaymentGateway.Shared.Infrastructure.Persistence;

namespace ChthonPaymentGateway.IntegrationTests.Api;

/// <summary>
/// Integration tests for Order API endpoints
/// Tests complete order lifecycle including CRUD operations, validation, and business rules
/// </summary>
public class OrderApiTests : IntegrationTestBase
{
    public OrderApiTests(PaymentGatewayWebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task CreateOrder_WithValidData_ShouldReturnCreated()
    {
        // Arrange
        var command = new CreateOrderCommand
        {
            MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            ExternalOrderId = "TEST_ORDER_001",
            Amount = 99.99m,
            Currency = "USD",
            Description = "Test order creation",
            CustomerEmail = "customer@test.com",
            Items = new List<OrderItemDto>
            {
                new() { Name = "Test Product", Quantity = 2, Price = 49.995m }
            },
            BillingAddress = new AddressDto
            {
                Street = "123 Test St",
                City = "Test City",
                State = "TS",
                Country = "US",
                PostalCode = "12345"
            }
        };

        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.PostAsJsonAsync("/api/orders", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var result = await response.Content.ReadFromJsonAsync<CreateOrderResponse>();
        result.Should().NotBeNull();
        result!.OrderId.Should().NotBeEmpty();
        result.Status.Should().Be("Pending");
        result.Amount.Should().Be(99.99m);

        // Verify order was created in database
        var dbContext = GetDbContext();
        var createdOrder = await dbContext.Set<OrderAggregate>()
            .FindAsync(result.OrderId);
        
        createdOrder.Should().NotBeNull();
        createdOrder!.ExternalOrderId.Should().Be("TEST_ORDER_001");
        createdOrder.Amount.Should().Be(99.99m);
        createdOrder.Status.Should().Be(OrderStatus.Pending);
    }

    [Fact]
    public async Task CreateOrder_WithInvalidAmount_ShouldReturnBadRequest()
    {
        // Arrange
        var command = new CreateOrderCommand
        {
            MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            ExternalOrderId = "TEST_ORDER_002",
            Amount = -10.00m, // Invalid negative amount
            Currency = "USD",
            Description = "Test order with invalid amount"
        };

        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.PostAsJsonAsync("/api/orders", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var errorContent = await response.Content.ReadAsStringAsync();
        errorContent.Should().Contain("Amount must be greater than zero");
    }

    [Fact]
    public async Task GetOrder_WithExistingId_ShouldReturnOrder()
    {
        // Arrange
        var orderId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.GetAsync($"/api/orders/{orderId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var order = await response.Content.ReadFromJsonAsync<GetOrderResponse>();
        order.Should().NotBeNull();
        order!.OrderId.Should().Be(orderId);
        order.ExternalOrderId.Should().Be("ORDER_001");
        order.Amount.Should().Be(100.50m);
        order.Status.Should().Be("Completed");
    }

    [Fact]
    public async Task GetOrder_WithNonExistentId_ShouldReturnNotFound()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.GetAsync($"/api/orders/{nonExistentId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateOrderStatus_WithValidTransition_ShouldSucceed()
    {
        // Arrange
        var orderId = Guid.Parse("44444444-4444-4444-4444-444444444444"); // Pending order
        var command = new UpdateOrderStatusCommand
        {
            OrderId = orderId,
            Status = "Confirmed",
            Reason = "Order confirmed by merchant"
        };

        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.PutAsJsonAsync($"/api/orders/{orderId}/status", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        // Verify status was updated in database
        await TestUtilities.AssertEventuallyAsync(async () =>
        {
            var dbContext = GetDbContext();
            var updatedOrder = await dbContext.Set<OrderAggregate>().FindAsync(orderId);
            return updatedOrder?.Status == OrderStatus.Confirmed;
        }, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task GetOrdersByMerchant_WithValidMerchant_ShouldReturnOrders()
    {
        // Arrange
        var merchantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.GetAsync($"/api/orders/merchant/{merchantId}?page=1&pageSize=10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<GetOrdersResponse>();
        result.Should().NotBeNull();
        result!.Orders.Should().NotBeEmpty();
        result.Orders.Should().AllSatisfy(order => order.MerchantId.Should().Be(merchantId));
        result.TotalCount.Should().BeGreaterThan(0);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
    }

    [Fact]
    public async Task CancelOrder_WithCancellableOrder_ShouldSucceed()
    {
        // Arrange - Create a new order that can be cancelled
        var createCommand = new CreateOrderCommand
        {
            MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            ExternalOrderId = "CANCEL_TEST_ORDER",
            Amount = 50.00m,
            Currency = "USD",
            Description = "Order to be cancelled"
        };

        using var client = TestUtilities.CreateAuthenticatedClient(Factory);
        
        var createResponse = await client.PostAsJsonAsync("/api/orders", createCommand);
        var createResult = await createResponse.Content.ReadFromJsonAsync<CreateOrderResponse>();

        var cancelCommand = new CancelOrderCommand
        {
            OrderId = createResult!.OrderId,
            Reason = "Customer requested cancellation"
        };

        // Act
        var response = await client.PostAsJsonAsync($"/api/orders/{createResult.OrderId}/cancel", cancelCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        // Verify order was cancelled
        await TestUtilities.AssertEventuallyAsync(async () =>
        {
            var dbContext = GetDbContext();
            var cancelledOrder = await dbContext.Set<OrderAggregate>().FindAsync(createResult.OrderId);
            return cancelledOrder?.Status == OrderStatus.Cancelled;
        }, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task GetOrderAnalytics_WithValidDateRange_ShouldReturnMetrics()
    {
        // Arrange
        var merchantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var startDate = DateTime.UtcNow.AddDays(-7).ToString("yyyy-MM-dd");
        var endDate = DateTime.UtcNow.ToString("yyyy-MM-dd");

        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.GetAsync(
            $"/api/orders/analytics/merchant/{merchantId}?startDate={startDate}&endDate={endDate}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var analytics = await response.Content.ReadFromJsonAsync<OrderAnalyticsResponse>();
        analytics.Should().NotBeNull();
        analytics!.MerchantId.Should().Be(merchantId);
        analytics.TotalOrders.Should().BeGreaterThanOrEqualTo(0);
        analytics.TotalAmount.Should().BeGreaterThanOrEqualTo(0);
        analytics.StatusDistribution.Should().NotBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-currency")]
    [InlineData("TOOLONG")]
    public async Task CreateOrder_WithInvalidCurrency_ShouldReturnBadRequest(string currency)
    {
        // Arrange
        var command = new CreateOrderCommand
        {
            MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            ExternalOrderId = "CURRENCY_TEST",
            Amount = 100.00m,
            Currency = currency,
            Description = "Currency validation test"
        };

        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.PostAsJsonAsync("/api/orders", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateOrder_WithUnauthorizedApiKey_ShouldReturnUnauthorized()
    {
        // Arrange
        var command = new CreateOrderCommand
        {
            MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            ExternalOrderId = "UNAUTHORIZED_TEST",
            Amount = 100.00m,
            Currency = "USD",
            Description = "Unauthorized test"
        };

        using var client = TestUtilities.CreateAuthenticatedClient(Factory, "invalid_api_key");

        // Act
        var response = await client.PostAsJsonAsync("/api/orders", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetOrders_WithPagination_ShouldReturnCorrectPage()
    {
        // Arrange - Create multiple orders
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);
        var merchantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Create 5 additional orders
        for (int i = 1; i <= 5; i++)
        {
            var command = new CreateOrderCommand
            {
                MerchantId = merchantId,
                ExternalOrderId = $"PAGINATION_TEST_{i:D3}",
                Amount = i * 10.00m,
                Currency = "USD",
                Description = $"Pagination test order {i}"
            };

            await client.PostAsJsonAsync("/api/orders", command);
        }

        // Act
        var response = await client.GetAsync("/api/orders?page=1&pageSize=3");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<GetOrdersResponse>();
        result.Should().NotBeNull();
        result!.Orders.Should().HaveCountLessOrEqualTo(3);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(3);
        result.TotalCount.Should().BeGreaterThanOrEqualTo(5);
    }
}

// Response DTOs for testing
public class CreateOrderResponse
{
    public Guid OrderId { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class GetOrderResponse
{
    public Guid OrderId { get; set; }
    public Guid MerchantId { get; set; }
    public string ExternalOrderId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class GetOrdersResponse
{
    public List<GetOrderResponse> Orders { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class OrderAnalyticsResponse
{
    public Guid MerchantId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int TotalOrders { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal AverageAmount { get; set; }
    public Dictionary<string, int> StatusDistribution { get; set; } = new();
}

// DTO classes for testing
public class OrderItemDto
{
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
}

public class AddressDto
{
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
}
