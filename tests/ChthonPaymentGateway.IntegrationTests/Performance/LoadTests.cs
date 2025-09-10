using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using ChthonPaymentGateway.IntegrationTests.Infrastructure;
using ChthonPaymentGateway.Shared.Contracts.Orders;
using ChthonPaymentGateway.Shared.Contracts.Payments;

namespace ChthonPaymentGateway.IntegrationTests.Performance;

/// <summary>
/// Load testing to evaluate system behavior under realistic production loads
/// Tests sustained performance, resource utilization, and system stability
/// </summary>
public class LoadTests : IntegrationTestBase
{
    public LoadTests(PaymentGatewayWebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task SustainedLoad_NormalOperatingConditions_ShouldMaintainPerformance()
    {
        // Arrange - Simulate normal production load
        const int concurrentUsers = 50;
        const int operationsPerUser = 20;
        const int testDurationMinutes = 2;
        const int maxAcceptableResponseTimeMs = 3000;
        const double maxAcceptableFailureRate = 2.0; // 2% failure rate acceptable

        var results = new List<LoadTestResult>();
        var resultsLock = new object();
        var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromMinutes(testDurationMinutes));

        // Act
        var stopwatch = Stopwatch.StartNew();
        var userTasks = new List<Task>();

        for (int userId = 0; userId < concurrentUsers; userId++)
        {
            int currentUserId = userId;
            userTasks.Add(SimulateUser(currentUserId, operationsPerUser, results, resultsLock, 
                                       cancellationTokenSource.Token));
        }

        await Task.WhenAll(userTasks);
        stopwatch.Stop();

        // Assert
        var successfulOperations = results.Where(r => r.Success).ToList();
        var failedOperations = results.Where(r => !r.Success).ToList();
        var failureRate = (double)failedOperations.Count / results.Count * 100;
        
        var averageResponseTime = successfulOperations.Any() 
            ? successfulOperations.Average(r => r.ResponseTime.TotalMilliseconds)
            : 0;
        
        var p95ResponseTime = successfulOperations.Any()
            ? CalculatePercentile(successfulOperations.Select(r => r.ResponseTime.TotalMilliseconds), 95)
            : 0;

        failureRate.Should().BeLessThan(maxAcceptableFailureRate, 
            $"Failure rate should be less than {maxAcceptableFailureRate}%");
        averageResponseTime.Should().BeLessThan(maxAcceptableResponseTimeMs, 
            $"Average response time should be less than {maxAcceptableResponseTimeMs}ms");

        Console.WriteLine($"Sustained Load Test Results:");
        Console.WriteLine($"  Test Duration: {stopwatch.Elapsed.TotalMinutes:F2} minutes");
        Console.WriteLine($"  Concurrent Users: {concurrentUsers}");
        Console.WriteLine($"  Operations per User: {operationsPerUser}");
        Console.WriteLine($"  Total Operations: {results.Count}");
        Console.WriteLine($"  Successful Operations: {successfulOperations.Count}");
        Console.WriteLine($"  Failed Operations: {failedOperations.Count}");
        Console.WriteLine($"  Failure Rate: {failureRate:F2}%");
        Console.WriteLine($"  Average Response Time: {averageResponseTime:F2}ms");
        Console.WriteLine($"  95th Percentile Response Time: {p95ResponseTime:F2}ms");
        Console.WriteLine($"  Throughput: {successfulOperations.Count / stopwatch.Elapsed.TotalSeconds:F2} ops/sec");

        // Analyze performance over time
        AnalyzePerformanceOverTime(successfulOperations);
    }

    [Fact]
    public async Task RampUpLoad_GradualIncreaseInTraffic_ShouldScaleGracefully()
    {
        // Arrange - Simulate gradual ramp-up of traffic
        const int maxConcurrentUsers = 100;
        const int rampUpSteps = 10;
        const int operationsPerStep = 50;
        const int stepDurationSeconds = 30;

        var allResults = new List<LoadTestResult>();
        var resultsLock = new object();
        var stepResults = new List<(int Users, double AvgResponseTime, double FailureRate, double Throughput)>();

        // Act - Ramp up load gradually
        for (int step = 1; step <= rampUpSteps; step++)
        {
            var currentUsers = (maxConcurrentUsers * step) / rampUpSteps;
            var stepStopwatch = Stopwatch.StartNew();
            
            Console.WriteLine($"Load Step {step}/{rampUpSteps}: {currentUsers} concurrent users");

            var userTasks = new List<Task>();
            for (int userId = 0; userId < currentUsers; userId++)
            {
                int currentUserId = userId;
                userTasks.Add(SimulateUser(currentUserId, operationsPerStep / rampUpSteps, 
                                           allResults, resultsLock, CancellationToken.None));
            }

            await Task.WhenAll(userTasks);
            stepStopwatch.Stop();

            // Analyze this step's results
            var stepOperations = allResults
                .Where(r => r.Timestamp >= stepStopwatch.ElapsedMilliseconds - stepDurationSeconds * 1000)
                .ToList();
            
            if (stepOperations.Any())
            {
                var successfulOps = stepOperations.Where(r => r.Success).ToList();
                var avgResponseTime = successfulOps.Any() ? successfulOps.Average(r => r.ResponseTime.TotalMilliseconds) : 0;
                var failureRate = (double)(stepOperations.Count - successfulOps.Count) / stepOperations.Count * 100;
                var throughput = successfulOps.Count / stepStopwatch.Elapsed.TotalSeconds;

                stepResults.Add((currentUsers, avgResponseTime, failureRate, throughput));
            }

            // Brief pause between steps
            await Task.Delay(1000);
        }

        // Assert
        var lastStepResult = stepResults.LastOrDefault();
        lastStepResult.FailureRate.Should().BeLessThan(5, "Failure rate should remain manageable at peak load");
        lastStepResult.AvgResponseTime.Should().BeLessThan(5000, "Response time should not degrade excessively");

        Console.WriteLine($"\nRamp-Up Load Test Results:");
        Console.WriteLine($"  Max Concurrent Users: {maxConcurrentUsers}");
        Console.WriteLine($"  Ramp-Up Steps: {rampUpSteps}");
        Console.WriteLine($"  Total Operations: {allResults.Count}");

        Console.WriteLine("\nStep-by-Step Performance:");
        foreach (var (users, avgResponseTime, failureRate, throughput) in stepResults)
        {
            Console.WriteLine($"  {users,3} users: {avgResponseTime,6:F1}ms avg, {failureRate,5:F1}% failure, {throughput,6:F1} ops/sec");
        }
    }

    [Fact]
    public async Task PeakLoad_HighTrafficBurst_ShouldHandleSpikes()
    {
        // Arrange - Simulate sudden traffic spike
        const int baselineUsers = 20;
        const int peakUsers = 200;
        const int baselineDurationSeconds = 30;
        const int peakDurationSeconds = 60;
        const int cooldownDurationSeconds = 30;

        var allResults = new List<LoadTestResult>();
        var resultsLock = new object();

        // Act - Baseline → Peak → Cooldown
        Console.WriteLine("Starting baseline load...");
        var baselineStopwatch = Stopwatch.StartNew();
        await RunLoadPhase("Baseline", baselineUsers, baselineDurationSeconds, allResults, resultsLock);
        baselineStopwatch.Stop();

        Console.WriteLine("Starting peak load burst...");
        var peakStopwatch = Stopwatch.StartNew();
        await RunLoadPhase("Peak", peakUsers, peakDurationSeconds, allResults, resultsLock);
        peakStopwatch.Stop();

        Console.WriteLine("Starting cooldown phase...");
        var cooldownStopwatch = Stopwatch.StartNew();
        await RunLoadPhase("Cooldown", baselineUsers, cooldownDurationSeconds, allResults, resultsLock);
        cooldownStopwatch.Stop();

        // Assert - Analyze different phases
        var baselineResults = allResults.Where(r => r.Phase == "Baseline").ToList();
        var peakResults = allResults.Where(r => r.Phase == "Peak").ToList();
        var cooldownResults = allResults.Where(r => r.Phase == "Cooldown").ToList();

        AnalyzePhasePerformance("Baseline", baselineResults);
        AnalyzePhasePerformance("Peak", peakResults);
        AnalyzePhasePerformance("Cooldown", cooldownResults);

        // Peak phase should handle increased load reasonably
        var peakFailureRate = (double)peakResults.Count(r => !r.Success) / peakResults.Count * 100;
        peakFailureRate.Should().BeLessThan(15, "Peak failure rate should be manageable");

        // Cooldown should show recovery
        var cooldownFailureRate = (double)cooldownResults.Count(r => !r.Success) / cooldownResults.Count * 100;
        cooldownFailureRate.Should().BeLessThanOrEqualTo(peakFailureRate, "System should recover during cooldown");
    }

    [Fact]
    public async Task EnduranceTest_ExtendedOperation_ShouldMaintainStability()
    {
        // Arrange - Long-running test to check for memory leaks, connection issues, etc.
        const int concurrentUsers = 30;
        const int testDurationMinutes = 5; // Extended test
        const int samplingIntervalSeconds = 30;

        var results = new List<LoadTestResult>();
        var resultsLock = new object();
        var samples = new List<(TimeSpan Elapsed, int Operations, double AvgResponseTime, double FailureRate, long MemoryMB)>();

        var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromMinutes(testDurationMinutes));
        var testStopwatch = Stopwatch.StartNew();

        // Start background sampling
        var samplingTask = Task.Run(async () =>
        {
            while (!cancellationTokenSource.Token.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(samplingIntervalSeconds), cancellationTokenSource.Token);
                
                lock (resultsLock)
                {
                    var recentResults = results
                        .Where(r => r.Timestamp >= testStopwatch.ElapsedMilliseconds - samplingIntervalSeconds * 1000)
                        .ToList();
                    
                    if (recentResults.Any())
                    {
                        var successfulOps = recentResults.Where(r => r.Success).ToList();
                        var avgResponseTime = successfulOps.Any() ? successfulOps.Average(r => r.ResponseTime.TotalMilliseconds) : 0;
                        var failureRate = (double)(recentResults.Count - successfulOps.Count) / recentResults.Count * 100;
                        var memoryMB = GC.GetTotalMemory(false) / 1024 / 1024;

                        samples.Add((testStopwatch.Elapsed, recentResults.Count, avgResponseTime, failureRate, memoryMB));
                    }
                }
            }
        });

        // Act - Run continuous load
        var userTasks = new List<Task>();
        for (int userId = 0; userId < concurrentUsers; userId++)
        {
            int currentUserId = userId;
            userTasks.Add(SimulateContinuousUser(currentUserId, results, resultsLock, cancellationTokenSource.Token));
        }

        await Task.WhenAll(userTasks.Concat(new[] { samplingTask }));
        testStopwatch.Stop();

        // Assert - Check for stability over time
        var totalOperations = results.Count;
        var successfulOperations = results.Where(r => r.Success).ToList();
        var overallFailureRate = (double)(totalOperations - successfulOperations.Count) / totalOperations * 100;

        overallFailureRate.Should().BeLessThan(5, "Overall failure rate should remain low during endurance test");
        
        // Check for performance degradation over time
        if (samples.Count >= 3)
        {
            var firstThird = samples.Take(samples.Count / 3).Average(s => s.AvgResponseTime);
            var lastThird = samples.TakeLast(samples.Count / 3).Average(s => s.AvgResponseTime);
            var performanceDegradation = (lastThird - firstThird) / firstThird * 100;

            performanceDegradation.Should().BeLessThan(50, "Performance should not degrade significantly over time");
        }

        Console.WriteLine($"Endurance Test Results:");
        Console.WriteLine($"  Test Duration: {testStopwatch.Elapsed.TotalMinutes:F2} minutes");
        Console.WriteLine($"  Concurrent Users: {concurrentUsers}");
        Console.WriteLine($"  Total Operations: {totalOperations}");
        Console.WriteLine($"  Successful Operations: {successfulOperations.Count}");
        Console.WriteLine($"  Overall Failure Rate: {overallFailureRate:F2}%");
        Console.WriteLine($"  Average Throughput: {successfulOperations.Count / testStopwatch.Elapsed.TotalMinutes:F2} ops/min");

        Console.WriteLine("\nPerformance Samples:");
        foreach (var sample in samples)
        {
            Console.WriteLine($"  {sample.Elapsed.TotalMinutes,5:F1}min: {sample.AvgResponseTime,6:F1}ms avg, " +
                              $"{sample.FailureRate,5:F1}% failure, {sample.MemoryMB,4} MB");
        }
    }

    // Helper methods
    private async Task SimulateUser(int userId, int operationsPerUser, List<LoadTestResult> results, 
                                   object resultsLock, CancellationToken cancellationToken)
    {
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);
        
        for (int op = 0; op < operationsPerUser && !cancellationToken.IsCancellationRequested; op++)
        {
            var result = await ExecuteRandomOperation(client, userId, op);
            
            lock (resultsLock)
            {
                results.Add(result);
            }

            // Random delay between operations (simulate user behavior)
            await Task.Delay(Random.Shared.Next(100, 1000), cancellationToken);
        }
    }

    private async Task SimulateContinuousUser(int userId, List<LoadTestResult> results, 
                                             object resultsLock, CancellationToken cancellationToken)
    {
        using var client = TestUtilities.CreateAuthenticatedClient(Factory);
        int operationCounter = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            var result = await ExecuteRandomOperation(client, userId, operationCounter++);
            
            lock (resultsLock)
            {
                results.Add(result);
            }

            // Random delay between operations
            await Task.Delay(Random.Shared.Next(200, 2000), cancellationToken);
        }
    }

    private async Task<LoadTestResult> ExecuteRandomOperation(HttpClient client, int userId, int operationId)
    {
        var stopwatch = Stopwatch.StartNew();
        var operationType = Random.Shared.Next(0, 4); // 0=Create Order, 1=Get Orders, 2=Process Payment, 3=Get Payments
        
        try
        {
            HttpResponseMessage response;
            string operation;

            switch (operationType)
            {
                case 0: // Create Order
                    var createOrderCommand = new CreateOrderCommand
                    {
                        MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        ExternalOrderId = $"LOAD_TEST_U{userId}_O{operationId}",
                        Amount = 50.00m + Random.Shared.Next(1, 100),
                        Currency = "USD",
                        Description = $"Load test order from user {userId}"
                    };
                    response = await client.PostAsJsonAsync("/api/orders", createOrderCommand);
                    operation = "CreateOrder";
                    break;

                case 1: // Get Orders
                    response = await client.GetAsync($"/api/orders?page={Random.Shared.Next(1, 3)}&pageSize=10");
                    operation = "GetOrders";
                    break;

                case 2: // Get Payments (most likely to succeed)
                    response = await client.GetAsync($"/api/payments?page={Random.Shared.Next(1, 3)}&pageSize=10");
                    operation = "GetPayments";
                    break;

                case 3: // Get Order Analytics
                default:
                    response = await client.GetAsync("/api/orders/analytics/merchant/11111111-1111-1111-1111-111111111111");
                    operation = "GetAnalytics";
                    break;
            }

            stopwatch.Stop();
            response.Dispose();

            return new LoadTestResult
            {
                UserId = userId,
                OperationId = operationId,
                Operation = operation,
                Success = response.IsSuccessStatusCode,
                ResponseTime = stopwatch.Elapsed,
                StatusCode = response.StatusCode,
                Timestamp = Environment.TickCount64,
                Phase = "" // Will be set by calling method if needed
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return new LoadTestResult
            {
                UserId = userId,
                OperationId = operationId,
                Operation = "Exception",
                Success = false,
                ResponseTime = stopwatch.Elapsed,
                StatusCode = HttpStatusCode.InternalServerError,
                Error = ex.Message,
                Timestamp = Environment.TickCount64,
                Phase = ""
            };
        }
    }

    private async Task RunLoadPhase(string phaseName, int users, int durationSeconds, 
                                   List<LoadTestResult> allResults, object resultsLock)
    {
        var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromSeconds(durationSeconds));
        var userTasks = new List<Task>();

        for (int userId = 0; userId < users; userId++)
        {
            int currentUserId = userId;
            userTasks.Add(Task.Run(async () =>
            {
                using var client = TestUtilities.CreateAuthenticatedClient(Factory);
                int operationCounter = 0;

                while (!cancellationTokenSource.Token.IsCancellationRequested)
                {
                    var result = await ExecuteRandomOperation(client, currentUserId, operationCounter++);
                    result.Phase = phaseName;
                    
                    lock (resultsLock)
                    {
                        allResults.Add(result);
                    }

                    await Task.Delay(Random.Shared.Next(100, 500), cancellationTokenSource.Token);
                }
            }));
        }

        await Task.WhenAll(userTasks);
    }

    private void AnalyzePhasePerformance(string phaseName, List<LoadTestResult> results)
    {
        if (!results.Any()) return;

        var successfulOps = results.Where(r => r.Success).ToList();
        var failureRate = (double)(results.Count - successfulOps.Count) / results.Count * 100;
        var avgResponseTime = successfulOps.Any() ? successfulOps.Average(r => r.ResponseTime.TotalMilliseconds) : 0;
        var p95ResponseTime = successfulOps.Any() 
            ? CalculatePercentile(successfulOps.Select(r => r.ResponseTime.TotalMilliseconds), 95) 
            : 0;

        Console.WriteLine($"\n{phaseName} Phase Performance:");
        Console.WriteLine($"  Total Operations: {results.Count}");
        Console.WriteLine($"  Successful Operations: {successfulOps.Count}");
        Console.WriteLine($"  Failure Rate: {failureRate:F2}%");
        Console.WriteLine($"  Average Response Time: {avgResponseTime:F2}ms");
        Console.WriteLine($"  95th Percentile Response Time: {p95ResponseTime:F2}ms");
    }

    private void AnalyzePerformanceOverTime(List<LoadTestResult> results)
    {
        if (!results.Any()) return;

        var timeWindows = results
            .GroupBy(r => r.Timestamp / 10000) // 10-second windows
            .OrderBy(g => g.Key)
            .Select(g => new
            {
                Window = g.Key,
                Operations = g.Count(),
                AvgResponseTime = g.Where(r => r.Success).Average(r => r.ResponseTime.TotalMilliseconds),
                FailureRate = (double)g.Count(r => !r.Success) / g.Count() * 100
            })
            .ToList();

        Console.WriteLine("\nPerformance Over Time (10s windows):");
        foreach (var window in timeWindows.Take(10)) // Show first 10 windows
        {
            Console.WriteLine($"  Window {window.Window}: {window.Operations} ops, " +
                              $"{window.AvgResponseTime:F1}ms avg, {window.FailureRate:F1}% failure");
        }
    }

    private static double CalculatePercentile(IEnumerable<double> values, int percentile)
    {
        var sorted = values.OrderBy(v => v).ToList();
        if (!sorted.Any()) return 0;
        
        var index = (percentile / 100.0) * (sorted.Count - 1);
        var lower = (int)Math.Floor(index);
        var upper = (int)Math.Ceiling(index);
        
        if (lower == upper) return sorted[lower];
        
        var weight = index - lower;
        return sorted[lower] * (1 - weight) + sorted[upper] * weight;
    }
}

public class LoadTestResult
{
    public int UserId { get; set; }
    public int OperationId { get; set; }
    public string Operation { get; set; } = "";
    public bool Success { get; set; }
    public TimeSpan ResponseTime { get; set; }
    public HttpStatusCode StatusCode { get; set; }
    public string Error { get; set; } = "";
    public long Timestamp { get; set; }
    public string Phase { get; set; } = "";
}
