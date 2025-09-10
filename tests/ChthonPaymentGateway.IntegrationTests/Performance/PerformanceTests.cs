using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using ChthonPaymentGateway.IntegrationTests.Infrastructure;
using ChthonPaymentGateway.Shared.Contracts.Orders;
using ChthonPaymentGateway.Shared.Contracts.Payments;

namespace ChthonPaymentGateway.IntegrationTests.Performance;

/// <summary>
/// Performance and load testing for the payment gateway
/// Tests system behavior under concurrent load and stress conditions
/// </summary>
public class PerformanceTests : IntegrationTestBase
{
    public PerformanceTests(PaymentGatewayWebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task CreateOrder_ConcurrentRequests_ShouldMaintainPerformance()
    {
        // Arrange
        const int concurrentRequests = 50;
        const int maxAcceptableResponseTimeMs = 2000;
        
        var tasks = new List<Task<(HttpResponseMessage Response, TimeSpan Duration)>>();
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var stopwatch = Stopwatch.StartNew();
        
        for (int i = 0; i < concurrentRequests; i++)
        {
            int requestIndex = i;
            tasks.Add(CreateOrderWithTiming(client, requestIndex));
        }

        var results = await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert
        var successfulRequests = results.Where(r => r.Response.IsSuccessStatusCode).ToList();
        var averageResponseTime = results.Average(r => r.Duration.TotalMilliseconds);
        var maxResponseTime = results.Max(r => r.Duration.TotalMilliseconds);
        
        successfulRequests.Should().HaveCount(concurrentRequests, "All requests should succeed");
        averageResponseTime.Should().BeLessThan(maxAcceptableResponseTimeMs, 
            $"Average response time should be less than {maxAcceptableResponseTimeMs}ms");
        
        Console.WriteLine($"Concurrent Order Creation Performance:");
        Console.WriteLine($"  Total Requests: {concurrentRequests}");
        Console.WriteLine($"  Successful: {successfulRequests.Count}");
        Console.WriteLine($"  Total Time: {stopwatch.ElapsedMilliseconds}ms");
        Console.WriteLine($"  Average Response Time: {averageResponseTime:F2}ms");
        Console.WriteLine($"  Max Response Time: {maxResponseTime:F2}ms");
        Console.WriteLine($"  Requests/Second: {concurrentRequests / stopwatch.Elapsed.TotalSeconds:F2}");

        // Cleanup
        foreach (var result in results)
        {
            result.Response.Dispose();
        }
    }

    [Fact]
    public async Task ProcessPayment_LoadTesting_ShouldHandleHighThroughput()
    {
        // Arrange
        const int numberOfPayments = 100;
        const int batchSize = 10;
        const int maxAcceptableResponseTimeMs = 5000;

        // Pre-create orders for payment processing
        var orders = await CreateTestOrders(numberOfPayments);
        var paymentTasks = new List<Task<(bool Success, TimeSpan Duration, string Error)>>();

        using var client = TestUtilities.CreateAuthenticatedClient(Factory);

        // Act
        var stopwatch = Stopwatch.StartNew();
        
        // Process payments in batches to avoid overwhelming the system
        for (int batch = 0; batch < numberOfPayments / batchSize; batch++)
        {
            var batchTasks = new List<Task<(bool Success, TimeSpan Duration, string Error)>>();
            
            for (int i = 0; i < batchSize; i++)
            {
                int orderIndex = batch * batchSize + i;
                if (orderIndex < orders.Count)
                {
                    batchTasks.Add(ProcessPaymentWithTiming(client, orders[orderIndex]));
                }
            }
            
            var batchResults = await Task.WhenAll(batchTasks);
            paymentTasks.AddRange(batchResults.Select(Task.FromResult));
            
            // Small delay between batches
            await Task.Delay(100);
        }

        var results = await Task.WhenAll(paymentTasks);
        stopwatch.Stop();

        // Assert
        var successfulPayments = results.Where(r => r.Success).ToList();
        var failedPayments = results.Where(r => !r.Success).ToList();
        var averageResponseTime = results.Where(r => r.Success).Average(r => r.Duration.TotalMilliseconds);
        
        var successRate = (double)successfulPayments.Count / results.Length * 100;
        
        successRate.Should().BeGreaterThan(95, "Success rate should be > 95%");
        averageResponseTime.Should().BeLessThan(maxAcceptableResponseTimeMs,
            $"Average payment processing time should be < {maxAcceptableResponseTimeMs}ms");

        Console.WriteLine($"Payment Processing Load Test:");
        Console.WriteLine($"  Total Payments: {numberOfPayments}");
        Console.WriteLine($"  Successful: {successfulPayments.Count}");
        Console.WriteLine($"  Failed: {failedPayments.Count}");
        Console.WriteLine($"  Success Rate: {successRate:F2}%");
        Console.WriteLine($"  Total Time: {stopwatch.ElapsedMilliseconds}ms");
        Console.WriteLine($"  Average Response Time: {averageResponseTime:F2}ms");
        Console.WriteLine($"  Throughput: {successfulPayments.Count / stopwatch.Elapsed.TotalSeconds:F2} payments/sec");

        // Log failure reasons
        if (failedPayments.Any())
        {
            Console.WriteLine("Failure reasons:");
            var failureGroups = failedPayments.GroupBy(f => f.Error);
            foreach (var group in failureGroups)
            {
                Console.WriteLine($"  {group.Key}: {group.Count()} occurrences");
            }
        }
    }

    [Fact]
    public async Task DatabaseOperations_HighConcurrency_ShouldMaintainPerformance()
    {
        // Arrange
        const int concurrentOperations = 25;
        var tasks = new List<Task<TimeSpan>>();

        // Act - Mix of read and write operations
        var stopwatch = Stopwatch.StartNew();
        
        for (int i = 0; i < concurrentOperations; i++)
        {
            int operationIndex = i;
            
            if (operationIndex % 4 == 0)
            {
                // Read operation (25% of operations)
                tasks.Add(MeasureOperation(() => PerformReadOperation()));
            }
            else
            {
                // Write operation (75% of operations)
                tasks.Add(MeasureOperation(() => PerformWriteOperation(operationIndex)));
            }
        }

        var durations = await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert
        var averageDuration = durations.Average(d => d.TotalMilliseconds);
        var maxDuration = durations.Max(d => d.TotalMilliseconds);
        
        averageDuration.Should().BeLessThan(1000, "Average database operation should be < 1000ms");
        maxDuration.Should().BeLessThan(5000, "No operation should take > 5000ms");

        Console.WriteLine($"Database Performance Test:");
        Console.WriteLine($"  Concurrent Operations: {concurrentOperations}");
        Console.WriteLine($"  Total Time: {stopwatch.ElapsedMilliseconds}ms");
        Console.WriteLine($"  Average Operation Time: {averageDuration:F2}ms");
        Console.WriteLine($"  Max Operation Time: {maxDuration:F2}ms");
        Console.WriteLine($"  Operations/Second: {concurrentOperations / stopwatch.Elapsed.TotalSeconds:F2}");
    }

    [Fact]
    public async Task MemoryUsage_UnderLoad_ShouldRemainStable()
    {
        // Arrange
        const int iterations = 20;
        const int operationsPerIteration = 50;
        var memoryReadings = new List<long>();

        // Act
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            // Perform operations
            var tasks = Enumerable.Range(0, operationsPerIteration)
                .Select(async i =>
                {
                    using var client = TestUtilities.CreateAuthenticatedClient(Factory);
                    await CreateOrderWithTiming(client, iteration * operationsPerIteration + i);
                });

            await Task.WhenAll(tasks);

            // Force garbage collection and measure memory
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            var memoryBefore = GC.GetTotalMemory(false);
            memoryReadings.Add(memoryBefore);

            await Task.Delay(100); // Brief pause between iterations
        }

        // Assert
        var initialMemory = memoryReadings.First();
        var finalMemory = memoryReadings.Last();
        var maxMemory = memoryReadings.Max();
        var avgMemory = memoryReadings.Average();

        var memoryGrowth = (double)(finalMemory - initialMemory) / initialMemory * 100;
        
        memoryGrowth.Should().BeLessThan(50, "Memory usage should not grow by more than 50%");

        Console.WriteLine($"Memory Usage Analysis:");
        Console.WriteLine($"  Initial Memory: {initialMemory / 1024 / 1024:F2} MB");
        Console.WriteLine($"  Final Memory: {finalMemory / 1024 / 1024:F2} MB");
        Console.WriteLine($"  Max Memory: {maxMemory / 1024 / 1024:F2} MB");
        Console.WriteLine($"  Average Memory: {avgMemory / 1024 / 1024:F2} MB");
        Console.WriteLine($"  Memory Growth: {memoryGrowth:F2}%");
    }

    [Fact]
    public async Task EventStore_HighVolumeEvents_ShouldMaintainPerformance()
    {
        // Arrange
        const int numberOfAggregates = 10;
        const int eventsPerAggregate = 100;
        
        var eventStore = GetService<IEventStore>();
        var tasks = new List<Task<TimeSpan>>();

        // Act
        var stopwatch = Stopwatch.StartNew();
        
        for (int aggIndex = 0; aggIndex < numberOfAggregates; aggIndex++)
        {
            int aggregateIndex = aggIndex;
            tasks.Add(Task.Run(async () =>
            {
                var operationStopwatch = Stopwatch.StartNew();
                var aggregateId = $"perf_test_aggregate_{aggregateIndex}";
                
                for (int eventIndex = 0; eventIndex < eventsPerAggregate; eventIndex++)
                {
                    var events = new List<IDomainEvent>
                    {
                        new TestEvent(aggregateId, "PerfTestAggregate", eventIndex + 1, $"Event {eventIndex + 1} data")
                    };
                    
                    await eventStore.SaveEventsAsync(aggregateId, "PerfTestAggregate", events, eventIndex);
                }
                
                operationStopwatch.Stop();
                return operationStopwatch.Elapsed;
            }));
        }

        var durations = await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert
        var totalEvents = numberOfAggregates * eventsPerAggregate;
        var averageDuration = durations.Average(d => d.TotalMilliseconds);
        var eventsPerSecond = totalEvents / stopwatch.Elapsed.TotalSeconds;
        
        eventsPerSecond.Should().BeGreaterThan(100, "Should process > 100 events/second");
        averageDuration.Should().BeLessThan(10000, "Average aggregate processing < 10 seconds");

        Console.WriteLine($"Event Store Performance:");
        Console.WriteLine($"  Total Events: {totalEvents}");
        Console.WriteLine($"  Aggregates: {numberOfAggregates}");
        Console.WriteLine($"  Total Time: {stopwatch.ElapsedMilliseconds}ms");
        Console.WriteLine($"  Average Aggregate Time: {averageDuration:F2}ms");
        Console.WriteLine($"  Events/Second: {eventsPerSecond:F2}");
    }

    // Helper methods
    private async Task<(HttpResponseMessage Response, TimeSpan Duration)> CreateOrderWithTiming(
        HttpClient client, int index)
    {
        var stopwatch = Stopwatch.StartNew();
        
        var command = new CreateOrderCommand
        {
            MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            ExternalOrderId = $"PERF_ORDER_{index:D6}",
            Amount = 50.00m + (index % 100),
            Currency = "USD",
            Description = $"Performance test order {index}"
        };

        var response = await client.PostAsJsonAsync("/api/orders", command);
        stopwatch.Stop();
        
        return (response, stopwatch.Elapsed);
    }

    private async Task<List<Guid>> CreateTestOrders(int count)
    {
        var orderIds = new List<Guid>();
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);
        
        for (int i = 0; i < count; i++)
        {
            var command = new CreateOrderCommand
            {
                MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                ExternalOrderId = $"LOAD_TEST_ORDER_{i:D6}",
                Amount = 100.00m + (i % 50),
                Currency = "USD",
                Description = $"Load test order {i}"
            };

            var response = await client.PostAsJsonAsync("/api/orders", command);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<CreateOrderResponse>();
                orderIds.Add(result!.OrderId);
            }
        }
        
        return orderIds;
    }

    private async Task<(bool Success, TimeSpan Duration, string Error)> ProcessPaymentWithTiming(
        HttpClient client, Guid orderId)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            var command = new ProcessPaymentCommand
            {
                OrderId = orderId,
                Amount = 100.00m,
                Currency = "USD",
                PaymentMethod = "CreditCard",
                PaymentDetails = new PaymentDetailsDto
                {
                    CardNumber = "4111111111111111",
                    ExpiryMonth = "12",
                    ExpiryYear = "2025",
                    Cvv = "123",
                    CardholderName = "Load Test"
                }
            };

            var response = await client.PostAsJsonAsync("/api/payments/process", command);
            stopwatch.Stop();
            
            return (response.IsSuccessStatusCode, stopwatch.Elapsed, 
                    response.IsSuccessStatusCode ? "" : $"HTTP {response.StatusCode}");
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return (false, stopwatch.Elapsed, ex.Message);
        }
    }

    private async Task<TimeSpan> MeasureOperation(Func<Task> operation)
    {
        var stopwatch = Stopwatch.StartNew();
        await operation();
        stopwatch.Stop();
        return stopwatch.Elapsed;
    }

    private async Task PerformReadOperation()
    {
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);
        await client.GetAsync("/api/orders?page=1&pageSize=10");
    }

    private async Task PerformWriteOperation(int index)
    {
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);
        
        var command = new CreateOrderCommand
        {
            MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            ExternalOrderId = $"DB_PERF_ORDER_{index}",
            Amount = 25.00m,
            Currency = "USD",
            Description = $"DB performance test order {index}"
        };

        await client.PostAsJsonAsync("/api/orders", command);
    }
}

// Test event class for event store performance testing
public class TestEvent : DomainEventBase
{
    public TestEvent(string aggregateId, string aggregateType, long aggregateVersion, string data)
        : base(aggregateId, aggregateType, aggregateVersion)
    {
        Data = data;
    }

    public string Data { get; }
}
