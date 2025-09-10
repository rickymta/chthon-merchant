using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using ChthonPaymentGateway.IntegrationTests.Infrastructure;
using ChthonPaymentGateway.Shared.Contracts.Payments;
using ChthonPaymentGateway.Shared.Infrastructure.Persistence;

namespace ChthonPaymentGateway.IntegrationTests.Api;

/// <summary>
/// Integration tests for Payment API endpoints
/// Tests payment processing, refunds, and payment lifecycle management
/// </summary>
public class PaymentApiTests : IntegrationTestBase
{
    public PaymentApiTests(PaymentGatewayWebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task ProcessPayment_WithValidData_ShouldReturnSuccess()
    {
        // Arrange
        var orderId = Guid.Parse("44444444-4444-4444-4444-444444444444"); // Pending order
        var command = new ProcessPaymentCommand
        {
            OrderId = orderId,
            Amount = 250.00m,
            Currency = "USD",
            PaymentMethod = "CreditCard",
            PaymentDetails = new PaymentDetailsDto
            {
                CardNumber = "4111111111111111",
                ExpiryMonth = "12",
                ExpiryYear = "2025",
                Cvv = "123",
                CardholderName = "Test User"
            },
            BillingAddress = new AddressDto
            {
                Street = "123 Payment St",
                City = "Payment City",
                State = "PC",
                Country = "US",
                PostalCode = "12345"
            }
        };

        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.PostAsJsonAsync("/api/payments/process", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<ProcessPaymentResponse>();
        result.Should().NotBeNull();
        result!.PaymentId.Should().NotBeEmpty();
        result.Status.Should().Be("Processing");
        result.TransactionId.Should().NotBeNullOrEmpty();

        // Verify payment was created in database
        await TestUtilities.AssertEventuallyAsync(async () =>
        {
            var dbContext = GetDbContext();
            var payment = await dbContext.Set<PaymentAggregate>().FindAsync(result.PaymentId);
            return payment != null && payment.OrderId == orderId;
        }, TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task ProcessPayment_WithInvalidAmount_ShouldReturnBadRequest()
    {
        // Arrange
        var orderId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var command = new ProcessPaymentCommand
        {
            OrderId = orderId,
            Amount = -100.00m, // Invalid negative amount
            Currency = "USD",
            PaymentMethod = "CreditCard"
        };

        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.PostAsJsonAsync("/api/payments/process", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var errorContent = await response.Content.ReadAsStringAsync();
        errorContent.Should().Contain("Amount must be greater than zero");
    }

    [Fact]
    public async Task GetPayment_WithExistingId_ShouldReturnPayment()
    {
        // Arrange
        var paymentId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.GetAsync($"/api/payments/{paymentId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var payment = await response.Content.ReadFromJsonAsync<GetPaymentResponse>();
        payment.Should().NotBeNull();
        payment!.PaymentId.Should().Be(paymentId);
        payment.Status.Should().Be("Completed");
        payment.Amount.Should().Be(100.50m);
        payment.TransactionId.Should().Be("TXN_001");
    }

    [Fact]
    public async Task RefundPayment_WithValidPayment_ShouldSucceed()
    {
        // Arrange
        var paymentId = Guid.Parse("55555555-5555-5555-5555-555555555555"); // Completed payment
        var command = new RefundPaymentCommand
        {
            PaymentId = paymentId,
            RefundAmount = 50.25m, // Partial refund
            Reason = "Customer requested partial refund"
        };

        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.PostAsJsonAsync($"/api/payments/{paymentId}/refund", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<RefundPaymentResponse>();
        result.Should().NotBeNull();
        result!.RefundId.Should().NotBeEmpty();
        result.RefundAmount.Should().Be(50.25m);
        result.Status.Should().Be("Processing");
    }

    [Fact]
    public async Task RefundPayment_WithAmountExceedingOriginal_ShouldReturnBadRequest()
    {
        // Arrange
        var paymentId = Guid.Parse("55555555-5555-5555-5555-555555555555"); // $100.50 payment
        var command = new RefundPaymentCommand
        {
            PaymentId = paymentId,
            RefundAmount = 200.00m, // Exceeds original amount
            Reason = "Invalid refund amount test"
        };

        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.PostAsJsonAsync($"/api/payments/{paymentId}/refund", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var errorContent = await response.Content.ReadAsStringAsync();
        errorContent.Should().Contain("Refund amount exceeds");
    }

    [Fact]
    public async Task GetPaymentsByOrder_WithValidOrderId_ShouldReturnPayments()
    {
        // Arrange
        var orderId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.GetAsync($"/api/payments/order/{orderId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<GetPaymentsResponse>();
        result.Should().NotBeNull();
        result!.Payments.Should().NotBeEmpty();
        result.Payments.Should().AllSatisfy(payment => payment.OrderId.Should().Be(orderId));
    }

    [Fact]
    public async Task GetPaymentAnalytics_WithValidDateRange_ShouldReturnMetrics()
    {
        // Arrange
        var merchantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var startDate = DateTime.UtcNow.AddDays(-7).ToString("yyyy-MM-dd");
        var endDate = DateTime.UtcNow.ToString("yyyy-MM-dd");

        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.GetAsync(
            $"/api/payments/analytics/merchant/{merchantId}?startDate={startDate}&endDate={endDate}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var analytics = await response.Content.ReadFromJsonAsync<PaymentAnalyticsResponse>();
        analytics.Should().NotBeNull();
        analytics!.MerchantId.Should().Be(merchantId);
        analytics.TotalVolume.Should().BeGreaterThanOrEqualTo(0);
        analytics.SuccessRate.Should().BeInRange(0, 100);
        analytics.StatusDistribution.Should().NotBeNull();
        analytics.MethodDistribution.Should().NotBeNull();
    }

    [Theory]
    [InlineData("4000000000000002")] // Declined card
    [InlineData("4000000000000127")] // Incorrect CVC
    [InlineData("4000000000000069")] // Expired card
    public async Task ProcessPayment_WithTestDeclineCards_ShouldHandleFailures(string cardNumber)
    {
        // Arrange
        var orderId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var command = new ProcessPaymentCommand
        {
            OrderId = orderId,
            Amount = 100.00m,
            Currency = "USD",
            PaymentMethod = "CreditCard",
            PaymentDetails = new PaymentDetailsDto
            {
                CardNumber = cardNumber,
                ExpiryMonth = "12",
                ExpiryYear = "2025",
                Cvv = "123",
                CardholderName = "Test Decline"
            }
        };

        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.PostAsJsonAsync("/api/payments/process", command);

        // Assert - Should either fail immediately or process then fail
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            errorContent.Should().Contain("declined", StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            
            var result = await response.Content.ReadFromJsonAsync<ProcessPaymentResponse>();
            result.Should().NotBeNull();
            
            // Wait for payment to be processed and potentially fail
            await Task.Delay(2000);
            
            var paymentResponse = await client.GetAsync($"/api/payments/{result!.PaymentId}");
            var payment = await paymentResponse.Content.ReadFromJsonAsync<GetPaymentResponse>();
            
            // Payment should eventually fail
            payment!.Status.Should().BeOneOf("Failed", "Declined");
        }
    }

    [Fact]
    public async Task ProcessPayment_ConcurrentRequests_ShouldHandleIdempotency()
    {
        // Arrange
        var orderId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var idempotencyKey = Guid.NewGuid().ToString();
        
        var command = new ProcessPaymentCommand
        {
            OrderId = orderId,
            Amount = 75.00m,
            Currency = "USD",
            PaymentMethod = "CreditCard",
            PaymentDetails = new PaymentDetailsDto
            {
                CardNumber = "4111111111111111",
                ExpiryMonth = "12",
                ExpiryYear = "2025",
                Cvv = "123",
                CardholderName = "Idempotency Test"
            }
        };

        using var client1 = TestUtilities.CreateAuthenticatedClient(Factory);
        using var client2 = TestUtilities.CreateAuthenticatedClient(Factory);
        
        // Add idempotency headers
        client1.DefaultRequestHeaders.Add("Idempotency-Key", idempotencyKey);
        client2.DefaultRequestHeaders.Add("Idempotency-Key", idempotencyKey);

        // Act - Send concurrent requests with same idempotency key
        var task1 = client1.PostAsJsonAsync("/api/payments/process", command);
        var task2 = client2.PostAsJsonAsync("/api/payments/process", command);
        
        var responses = await Task.WhenAll(task1, task2);

        // Assert
        var successfulResponses = responses.Where(r => r.StatusCode == HttpStatusCode.OK).ToList();
        var conflictResponses = responses.Where(r => r.StatusCode == HttpStatusCode.Conflict).ToList();
        
        // One should succeed, one should return conflict (or both succeed with same result)
        successfulResponses.Should().HaveCount(1);
        
        if (conflictResponses.Any())
        {
            conflictResponses.Should().HaveCount(1);
        }
    }

    [Fact]
    public async Task GetPaymentHistory_WithValidPaymentId_ShouldReturnHistory()
    {
        // Arrange
        var paymentId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var response = await client.GetAsync($"/api/payments/{paymentId}/history");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var history = await response.Content.ReadFromJsonAsync<PaymentHistoryResponse>();
        history.Should().NotBeNull();
        history!.PaymentId.Should().Be(paymentId);
        history.Events.Should().NotBeEmpty();
        history.Events.Should().BeInAscendingOrder(e => e.Timestamp);
    }
}

// Response DTOs for testing
public class ProcessPaymentResponse
{
    public Guid PaymentId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string TransactionId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class GetPaymentResponse
{
    public Guid PaymentId { get; set; }
    public Guid OrderId { get; set; }
    public Guid MerchantId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public string TransactionId { get; set; } = string.Empty;
    public string? GatewayTransactionId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class RefundPaymentResponse
{
    public Guid RefundId { get; set; }
    public Guid PaymentId { get; set; }
    public decimal RefundAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class GetPaymentsResponse
{
    public List<GetPaymentResponse> Payments { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class PaymentAnalyticsResponse
{
    public Guid MerchantId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal TotalVolume { get; set; }
    public int TotalTransactions { get; set; }
    public decimal SuccessRate { get; set; }
    public Dictionary<string, int> StatusDistribution { get; set; } = new();
    public Dictionary<string, decimal> MethodDistribution { get; set; } = new();
}

public class PaymentHistoryResponse
{
    public Guid PaymentId { get; set; }
    public List<PaymentHistoryEvent> Events { get; set; } = new();
}

public class PaymentHistoryEvent
{
    public string EventType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public DateTime Timestamp { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
}

public class PaymentDetailsDto
{
    public string CardNumber { get; set; } = string.Empty;
    public string ExpiryMonth { get; set; } = string.Empty;
    public string ExpiryYear { get; set; } = string.Empty;
    public string Cvv { get; set; } = string.Empty;
    public string CardholderName { get; set; } = string.Empty;
}
