using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Channels;
using FluentAssertions;
using ChthonPaymentGateway.IntegrationTests.Infrastructure;
using ChthonPaymentGateway.Shared.Contracts.Orders;
using ChthonPaymentGateway.Shared.Contracts.Payments;

namespace ChthonPaymentGateway.IntegrationTests.Performance;

/// <summary>
/// Stress testing to evaluate system behavior under extreme conditions
/// Tests system limits, failure modes, and recovery capabilities
/// </summary>
public class StressTests : IntegrationTestBase
{
    public StressTests(PaymentGatewayWebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task SystemUnderStress_ExtremeConcurrentLoad_ShouldMaintainStability()
    {
        // Arrange
        const int maxConcurrentRequests = 200;
        const int totalRequests = 1000;
        const int maxAcceptableFailureRate = 10; // 10% failure rate acceptable under stress
        
        var semaphore = new SemaphoreSlim(maxConcurrentRequests);
        var results = new List<(bool Success, TimeSpan Duration, HttpStatusCode StatusCode, string Error)>();
        var resultsLock = new object();
        
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);
        client.Timeout = TimeSpan.FromMinutes(5); // Increase timeout for stress conditions

        // Act
        var stopwatch = Stopwatch.StartNew();
        var tasks = new List<Task>();

        for (int i = 0; i < totalRequests; i++)
        {
            int requestIndex = i;
            tasks.Add(ProcessStressRequest(client, semaphore, requestIndex, results, resultsLock));
        }

        await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert
        var successfulRequests = results.Where(r => r.Success).ToList();
        var failedRequests = results.Where(r => !r.Success).ToList();
        var failureRate = (double)failedRequests.Count / results.Count * 100;
        
        var averageResponseTime = successfulRequests.Any() 
            ? successfulRequests.Average(r => r.Duration.TotalMilliseconds)
            : 0;

        // Under stress, we allow higher failure rates but system should not completely fail
        failureRate.Should().BeLessThan(maxAcceptableFailureRate, 
            $"Failure rate under stress should be < {maxAcceptableFailureRate}%");
        successfulRequests.Should().NotBeEmpty("Some requests should succeed even under stress");

        Console.WriteLine($"Stress Test Results:");
        Console.WriteLine($"  Total Requests: {totalRequests}");
        Console.WriteLine($"  Max Concurrent: {maxConcurrentRequests}");
        Console.WriteLine($"  Successful: {successfulRequests.Count}");
        Console.WriteLine($"  Failed: {failedRequests.Count}");
        Console.WriteLine($"  Failure Rate: {failureRate:F2}%");
        Console.WriteLine($"  Total Time: {stopwatch.ElapsedMilliseconds}ms");
        Console.WriteLine($"  Average Success Response Time: {averageResponseTime:F2}ms");
        Console.WriteLine($"  Effective Throughput: {successfulRequests.Count / stopwatch.Elapsed.TotalSeconds:F2} req/sec");

        // Analyze failure patterns
        if (failedRequests.Any())
        {
            Console.WriteLine("\nFailure Analysis:");
            var statusCodeGroups = failedRequests.GroupBy(f => f.StatusCode);
            foreach (var group in statusCodeGroups)
            {
                Console.WriteLine($"  {group.Key}: {group.Count()} occurrences");
            }
        }
    }

    [Fact]
    public async Task PaymentProcessing_SimultaneousPayments_ShouldHandleRaceConditions()
    {
        // Arrange
        const int numberOfOrders = 20;
        const int paymentsPerOrder = 5; // Multiple attempts per order to test race conditions
        
        // Create orders first
        var orders = await CreateTestOrdersForStress(numberOfOrders);
        var allTasks = new List<Task<(Guid OrderId, bool Success, string Error, TimeSpan Duration)>>();

        // Act - Multiple concurrent payments per order to test race conditions
        var stopwatch = Stopwatch.StartNew();
        
        foreach (var orderId in orders)
        {
            for (int attempt = 0; attempt < paymentsPerOrder; attempt++)
            {
                int attemptNumber = attempt;
                allTasks.Add(Task.Run(async () =>
                {
                    using var client = TestUtilities.CreateAuthenticatedClient(Factory);
                    return await AttemptPaymentWithDetails(client, orderId, attemptNumber);
                }));
            }
        }

        var results = await Task.WhenAll(allTasks);
        stopwatch.Stop();

        // Assert
        var orderGroups = results.GroupBy(r => r.OrderId);
        var successfulOrders = 0;
        var duplicatePaymentAttempts = 0;

        foreach (var orderGroup in orderGroups)
        {
            var successfulPayments = orderGroup.Where(p => p.Success).ToList();
            var failedPayments = orderGroup.Where(p => !p.Success).ToList();

            // Each order should have exactly one successful payment
            if (successfulPayments.Count == 1)
            {
                successfulOrders++;
            }

            // Count attempts that failed due to duplicate/race conditions
            duplicatePaymentAttempts += failedPayments
                .Count(f => f.Error.Contains("already processed") || f.Error.Contains("duplicate"));
        }

        // All orders should have exactly one successful payment despite multiple attempts
        successfulOrders.Should().Be(numberOfOrders, 
            "Each order should have exactly one successful payment despite concurrent attempts");

        Console.WriteLine($"Race Condition Stress Test:");
        Console.WriteLine($"  Orders: {numberOfOrders}");
        Console.WriteLine($"  Payment Attempts per Order: {paymentsPerOrder}");
        Console.WriteLine($"  Total Attempts: {results.Length}");
        Console.WriteLine($"  Orders with Successful Payment: {successfulOrders}");
        Console.WriteLine($"  Duplicate Prevention Events: {duplicatePaymentAttempts}");
        Console.WriteLine($"  Total Time: {stopwatch.ElapsedMilliseconds}ms");
    }

    [Fact]
    public async Task MemoryStress_ContinuousOperations_ShouldNotCauseMemoryLeak()
    {
        // Arrange
        const int iterations = 50;
        const int operationsPerIteration = 100;
        var memoryReadings = new List<(int Iteration, long Memory, TimeSpan Time)>();
        var totalStopwatch = Stopwatch.StartNew();

        // Act
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            var iterationStopwatch = Stopwatch.StartNew();
            
            // Create many short-lived operations
            var tasks = Enumerable.Range(0, operationsPerIteration)
                .Select(async i =>
                {
                    using var client = TestUtilities.CreateAuthenticatedClient(Factory);
                    var command = new CreateOrderCommand
                    {
                        MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        ExternalOrderId = $"MEMORY_STRESS_{iteration}_{i}",
                        Amount = 10.00m + i,
                        Currency = "USD",
                        Description = $"Memory stress test order {iteration}-{i}"
                    };
                    
                    try
                    {
                        await client.PostAsJsonAsync("/api/orders", command);
                    }
                    catch
                    {
                        // Ignore individual failures in stress test
                    }
                });

            await Task.WhenAll(tasks);
            iterationStopwatch.Stop();

            // Force garbage collection and measure
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            var currentMemory = GC.GetTotalMemory(false);
            memoryReadings.Add((iteration, currentMemory, iterationStopwatch.Elapsed));

            if (iteration % 10 == 0)
            {
                Console.WriteLine($"Iteration {iteration}: {currentMemory / 1024 / 1024:F2} MB, " +
                                  $"Time: {iterationStopwatch.ElapsedMilliseconds}ms");
            }
        }

        totalStopwatch.Stop();

        // Assert
        var initialMemory = memoryReadings.First().Memory;
        var finalMemory = memoryReadings.Last().Memory;
        var maxMemory = memoryReadings.Max(r => r.Memory);
        var memoryGrowth = (double)(finalMemory - initialMemory) / initialMemory * 100;

        // Memory should not grow indefinitely - allow for some growth but not excessive
        memoryGrowth.Should().BeLessThan(200, "Memory should not grow by more than 200% over extended stress test");

        Console.WriteLine($"\nMemory Stress Test Results:");
        Console.WriteLine($"  Iterations: {iterations}");
        Console.WriteLine($"  Operations per Iteration: {operationsPerIteration}");
        Console.WriteLine($"  Total Operations: {iterations * operationsPerIteration}");
        Console.WriteLine($"  Initial Memory: {initialMemory / 1024 / 1024:F2} MB");
        Console.WriteLine($"  Final Memory: {finalMemory / 1024 / 1024:F2} MB");
        Console.WriteLine($"  Peak Memory: {maxMemory / 1024 / 1024:F2} MB");
        Console.WriteLine($"  Memory Growth: {memoryGrowth:F2}%");
        Console.WriteLine($"  Total Time: {totalStopwatch.ElapsedMilliseconds}ms");
    }

    [Fact]
    public async Task EventStore_ConcurrentAggregateModification_ShouldHandleContentionCorrectly()
    {
        // Arrange
        const int numberOfAggregates = 5;
        const int concurrentModifiersPerAggregate = 20;
        const int operationsPerModifier = 10;
        
        var eventStore = GetService<IEventStore>();
        var allTasks = new List<Task<(string AggregateId, bool Success, string Error)>>();

        // Act
        var stopwatch = Stopwatch.StartNew();
        
        for (int aggIndex = 0; aggIndex < numberOfAggregates; aggIndex++)
        {
            var aggregateId = $"stress_test_aggregate_{aggIndex}";
            
            // Create multiple concurrent modifiers for each aggregate
            for (int modifierIndex = 0; modifierIndex < concurrentModifiersPerAggregate; modifierIndex++)
            {
                int modifier = modifierIndex;
                allTasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        for (int op = 0; op < operationsPerModifier; op++)
                        {
                            var events = new List<IDomainEvent>
                            {
                                new TestEvent(aggregateId, "StressTestAggregate", -1, 
                                    $"Modifier {modifier}, Operation {op}")
                            };

                            // This should handle optimistic concurrency conflicts
                            var currentEvents = await eventStore.GetEventsAsync(aggregateId, "StressTestAggregate");
                            var expectedVersion = currentEvents.Count;
                            
                            try
                            {
                                await eventStore.SaveEventsAsync(aggregateId, "StressTestAggregate", events, expectedVersion);
                            }
                            catch (InvalidOperationException)
                            {
                                // Optimistic concurrency conflict - this is expected behavior
                                // Retry with updated version
                                var updatedEvents = await eventStore.GetEventsAsync(aggregateId, "StressTestAggregate");
                                var updatedVersion = updatedEvents.Count;
                                await eventStore.SaveEventsAsync(aggregateId, "StressTestAggregate", events, updatedVersion);
                            }
                        }
                        
                        return (aggregateId, true, "");
                    }
                    catch (Exception ex)
                    {
                        return (aggregateId, false, ex.Message);
                    }
                }));
            }
        }

        var results = await Task.WhenAll(allTasks);
        stopwatch.Stop();

        // Assert
        var successfulOperations = results.Where(r => r.Success).ToList();
        var failedOperations = results.Where(r => !r.Success).ToList();
        var successRate = (double)successfulOperations.Count / results.Length * 100;

        // Under high contention, we expect some operations to succeed
        // The system should handle conflicts gracefully
        successRate.Should().BeGreaterThan(50, "At least 50% of operations should succeed under contention");

        // Verify final state of aggregates
        var aggregateStates = new Dictionary<string, int>();
        for (int i = 0; i < numberOfAggregates; i++)
        {
            var aggregateId = $"stress_test_aggregate_{i}";
            var events = await eventStore.GetEventsAsync(aggregateId, "StressTestAggregate");
            aggregateStates[aggregateId] = events.Count;
        }

        Console.WriteLine($"Event Store Concurrency Stress Test:");
        Console.WriteLine($"  Aggregates: {numberOfAggregates}");
        Console.WriteLine($"  Modifiers per Aggregate: {concurrentModifiersPerAggregate}");
        Console.WriteLine($"  Operations per Modifier: {operationsPerModifier}");
        Console.WriteLine($"  Total Operations: {results.Length}");
        Console.WriteLine($"  Successful: {successfulOperations.Count}");
        Console.WriteLine($"  Failed: {failedOperations.Count}");
        Console.WriteLine($"  Success Rate: {successRate:F2}%");
        Console.WriteLine($"  Total Time: {stopwatch.ElapsedMilliseconds}ms");

        Console.WriteLine("\nFinal Aggregate States:");
        foreach (var kvp in aggregateStates)
        {
            Console.WriteLine($"  {kvp.Key}: {kvp.Value} events");
        }
    }

    [Fact]
    public async Task DatabaseConnectionPool_Exhaustion_ShouldHandleGracefully()
    {
        // Arrange
        const int connectionAttempts = 150; // Exceed typical pool size
        var tasks = new List<Task<(bool Success, TimeSpan Duration, string Error)>>();
        var semaphore = new SemaphoreSlim(connectionAttempts); // Allow all to run simultaneously

        // Act
        var stopwatch = Stopwatch.StartNew();
        
        for (int i = 0; i < connectionAttempts; i++)
        {
            int index = i;
            tasks.Add(Task.Run(async () =>
            {
                await semaphore.WaitAsync();
                try
                {
                    var operationStopwatch = Stopwatch.StartNew();
                    using var client = TestUtilities.CreateAuthenticatedClient(Factory);
                    
                    // Perform a database-intensive operation
                    var response = await client.GetAsync($"/api/orders?page=1&pageSize=50&search=test_{index}");
                    operationStopwatch.Stop();
                    
                    return (response.IsSuccessStatusCode, operationStopwatch.Elapsed, 
                            response.IsSuccessStatusCode ? "" : $"HTTP {response.StatusCode}");
                }
                catch (Exception ex)
                {
                    return (false, TimeSpan.Zero, ex.Message);
                }
                finally
                {
                    semaphore.Release();
                }
            }));
        }

        var results = await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert
        var successfulConnections = results.Where(r => r.Success).ToList();
        var failedConnections = results.Where(r => !r.Success).ToList();
        var successRate = (double)successfulConnections.Count / results.Length * 100;

        // System should handle connection pool exhaustion gracefully
        // Not all requests need to succeed, but system shouldn't crash
        successRate.Should().BeGreaterThan(30, "At least 30% of requests should succeed even with connection pressure");
        
        Console.WriteLine($"Connection Pool Stress Test:");
        Console.WriteLine($"  Connection Attempts: {connectionAttempts}");
        Console.WriteLine($"  Successful: {successfulConnections.Count}");
        Console.WriteLine($"  Failed: {failedConnections.Count}");
        Console.WriteLine($"  Success Rate: {successRate:F2}%");
        Console.WriteLine($"  Total Time: {stopwatch.ElapsedMilliseconds}ms");

        if (failedConnections.Any())
        {
            Console.WriteLine("\nFailure Analysis:");
            var errorGroups = failedConnections.GroupBy(f => f.Error);
            foreach (var group in errorGroups.Take(5)) // Show top 5 error types
            {
                Console.WriteLine($"  {group.Key}: {group.Count()} occurrences");
            }
        }
    }

    // Helper methods
    private async Task ProcessStressRequest(
        HttpClient client,
        SemaphoreSlim semaphore,
        int requestIndex,
        List<(bool Success, TimeSpan Duration, HttpStatusCode StatusCode, string Error)> results,
        object resultsLock)
    {
        await semaphore.WaitAsync();
        try
        {
            var stopwatch = Stopwatch.StartNew();
            
            var command = new CreateOrderCommand
            {
                MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                ExternalOrderId = $"STRESS_ORDER_{requestIndex:D6}",
                Amount = 20.00m + (requestIndex % 1000),
                Currency = "USD",
                Description = $"Stress test order {requestIndex}"
            };

            try
            {
                var response = await client.PostAsJsonAsync("/api/orders", command);
                stopwatch.Stop();
                
                lock (resultsLock)
                {
                    results.Add((response.IsSuccessStatusCode, stopwatch.Elapsed, response.StatusCode, ""));
                }
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                lock (resultsLock)
                {
                    results.Add((false, stopwatch.Elapsed, HttpStatusCode.InternalServerError, ex.Message));
                }
            }
        }
        finally
        {
            semaphore.Release();
        }
    }

    private async Task<List<Guid>> CreateTestOrdersForStress(int count)
    {
        var orderIds = new List<Guid>();
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);
        
        for (int i = 0; i < count; i++)
        {
            try
            {
                var command = new CreateOrderCommand
                {
                    MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    ExternalOrderId = $"RACE_TEST_ORDER_{i:D6}",
                    Amount = 150.00m,
                    Currency = "USD",
                    Description = $"Race condition test order {i}"
                };

                var response = await client.PostAsJsonAsync("/api/orders", command);
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<CreateOrderResponse>();
                    orderIds.Add(result!.OrderId);
                }
            }
            catch
            {
                // Continue with other orders if one fails
            }
        }
        
        return orderIds;
    }

    private async Task<(Guid OrderId, bool Success, string Error, TimeSpan Duration)> AttemptPaymentWithDetails(
        HttpClient client, Guid orderId, int attemptNumber)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            var command = new ProcessPaymentCommand
            {
                OrderId = orderId,
                Amount = 150.00m,
                Currency = "USD",
                PaymentMethod = "CreditCard",
                PaymentDetails = new PaymentDetailsDto
                {
                    CardNumber = "4111111111111111",
                    ExpiryMonth = "12",
                    ExpiryYear = "2025",
                    Cvv = "123",
                    CardholderName = $"Race Test {attemptNumber}"
                }
            };

            var response = await client.PostAsJsonAsync("/api/payments/process", command);
            stopwatch.Stop();
            
            if (response.IsSuccessStatusCode)
            {
                return (orderId, true, "", stopwatch.Elapsed);
            }
            else
            {
                var content = await response.Content.ReadAsStringAsync();
                return (orderId, false, $"HTTP {response.StatusCode}: {content}", stopwatch.Elapsed);
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return (orderId, false, ex.Message, stopwatch.Elapsed);
        }
    }
}
