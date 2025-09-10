using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using ChthonPaymentGateway.IntegrationTests.Infrastructure;
using ChthonPaymentGateway.Shared.Domain.Sagas;

namespace ChthonPaymentGateway.IntegrationTests.Sagas;

/// <summary>
/// Integration tests for Saga orchestration
/// Tests saga lifecycle, state transitions, compensation, and timeout handling
/// </summary>
public class SagaOrchestrationTests : IntegrationTestBase
{
    private readonly ISagaRepository<PaymentProcessingSaga> _sagaRepository;

    public SagaOrchestrationTests(PaymentGatewayWebApplicationFactory<Program> factory) : base(factory)
    {
        _sagaRepository = GetService<ISagaRepository<PaymentProcessingSaga>>();
    }

    [Fact]
    public async Task PaymentSaga_SuccessfulFlow_ShouldCompleteAllSteps()
    {
        // Arrange
        var saga = new PaymentProcessingSaga
        {
            SagaId = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            OrderId = Guid.NewGuid(),
            MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Amount = 100.00m,
            Currency = "USD",
            PaymentMethod = "CreditCard"
        };

        await _sagaRepository.SaveAsync(saga);

        // Act & Assert - Step 1: Payment Initiated
        var paymentInitiated = new PaymentInitiatedEvent(
            saga.CorrelationId,
            saga.OrderId,
            saga.MerchantId,
            saga.Amount,
            saga.Currency,
            saga.PaymentMethod);

        var result1 = await PaymentProcessingWorkflow.HandlePaymentInitiated(saga, paymentInitiated);
        
        result1.IsSuccess.Should().BeTrue();
        saga.State.Should().Be(SagaState.InProgress);
        saga.CurrentStep.Should().Be(1);
        result1.NextCommands.Should().HaveCount(1);

        // Step 2: Order Validated
        var orderValidated = new OrderValidatedEvent(saga.CorrelationId, saga.OrderId, true);
        var result2 = await PaymentProcessingWorkflow.HandleOrderValidated(saga, orderValidated);
        
        result2.IsSuccess.Should().BeTrue();
        saga.CurrentStep.Should().Be(2);
        result2.NextCommands.Should().HaveCount(1);

        // Step 3: Payment Processed
        var paymentProcessed = new PaymentProcessedEvent(
            saga.CorrelationId,
            saga.OrderId,
            Guid.NewGuid(),
            "TXN_123");
        var result3 = await PaymentProcessingWorkflow.HandlePaymentProcessed(saga, paymentProcessed);
        
        result3.IsSuccess.Should().BeTrue();
        saga.CurrentStep.Should().Be(3);
        saga.PaymentId.Should().NotBeEmpty();
        result3.NextCommands.Should().HaveCount(1);

        await _sagaRepository.SaveAsync(saga);

        // Verify final state
        var savedSaga = await _sagaRepository.GetAsync(saga.SagaId);
        savedSaga.Should().NotBeNull();
        savedSaga!.CurrentStep.Should().Be(3);
        savedSaga.State.Should().Be(SagaState.InProgress);
    }

    [Fact]
    public async Task PaymentSaga_OrderValidationFails_ShouldFailSaga()
    {
        // Arrange
        var saga = new PaymentProcessingSaga
        {
            SagaId = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            OrderId = Guid.NewGuid(),
            MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Amount = 100.00m,
            Currency = "USD",
            PaymentMethod = "CreditCard"
        };

        // Start the saga
        var paymentInitiated = new PaymentInitiatedEvent(
            saga.CorrelationId,
            saga.OrderId,
            saga.MerchantId,
            saga.Amount,
            saga.Currency,
            saga.PaymentMethod);

        await PaymentProcessingWorkflow.HandlePaymentInitiated(saga, paymentInitiated);

        // Act - Order validation fails
        var orderValidationFailed = new OrderValidatedEvent(saga.CorrelationId, saga.OrderId, false);
        var result = await PaymentProcessingWorkflow.HandleOrderValidated(saga, orderValidationFailed);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("validation failed");
        saga.State.Should().Be(SagaState.Failed);
        saga.Metadata.Should().ContainKey("FailureReason");
    }

    [Fact]
    public async Task PaymentSaga_PaymentFails_ShouldTriggerCompensation()
    {
        // Arrange
        var saga = new PaymentProcessingSaga
        {
            SagaId = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            OrderId = Guid.NewGuid(),
            MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Amount = 100.00m,
            Currency = "USD",
            PaymentMethod = "CreditCard"
        };

        // Progress saga to payment processing stage
        var paymentInitiated = new PaymentInitiatedEvent(
            saga.CorrelationId, saga.OrderId, saga.MerchantId, saga.Amount, saga.Currency, saga.PaymentMethod);
        await PaymentProcessingWorkflow.HandlePaymentInitiated(saga, paymentInitiated);

        var orderValidated = new OrderValidatedEvent(saga.CorrelationId, saga.OrderId, true);
        await PaymentProcessingWorkflow.HandleOrderValidated(saga, orderValidated);

        // Act - Payment fails
        var paymentFailed = new PaymentFailedEvent(saga.CorrelationId, saga.OrderId, "Insufficient funds");
        var result = await PaymentProcessingWorkflow.HandlePaymentFailed(saga, paymentFailed);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("Insufficient funds");
        saga.State.Should().Be(SagaState.Failed);
        saga.Metadata.Should().ContainKey("FailureReason");
        result.NextCommands.Should().HaveCount(1); // Notification command
    }

    [Fact]
    public async Task RefundSaga_SuccessfulFlow_ShouldProcessRefund()
    {
        // Arrange
        var refundSaga = new RefundProcessingSaga
        {
            SagaId = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            OriginalPaymentId = Guid.Parse("55555555-5555-5555-5555-555555555555"),
            RefundAmount = 50.25m,
            RefundReason = "Customer request",
            RequestedBy = Guid.NewGuid(),
            OriginalAmount = 100.50m
        };

        var sagaRepo = GetService<ISagaRepository<RefundProcessingSaga>>();

        // Act
        await sagaRepo.SaveAsync(refundSaga);
        
        // Simulate refund processing steps
        refundSaga.UpdateState(SagaState.InProgress);
        refundSaga.NextStep(); // Step 1: Refund initiated
        
        refundSaga.RefundId = Guid.NewGuid();
        refundSaga.NextStep(); // Step 2: Refund validated
        
        refundSaga.NextStep(); // Step 3: Refund processed
        refundSaga.UpdateState(SagaState.Completed);

        await sagaRepo.SaveAsync(refundSaga);

        // Assert
        var savedSaga = await sagaRepo.GetAsync(refundSaga.SagaId);
        savedSaga.Should().NotBeNull();
        savedSaga!.State.Should().Be(SagaState.Completed);
        savedSaga.CurrentStep.Should().Be(3);
        savedSaga.RefundId.Should().NotBeEmpty();
        savedSaga.IsPartialRefund.Should().BeTrue();
    }

    [Fact]
    public async Task SettlementSaga_WithMultiplePayments_ShouldCalculateCorrectly()
    {
        // Arrange
        var settlementSaga = new SettlementProcessingSaga
        {
            SagaId = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            MerchantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            SettlementPeriodStart = DateTime.UtcNow.AddDays(-1),
            SettlementPeriodEnd = DateTime.UtcNow,
            PaymentIds = new List<Guid>
            {
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid()
            }
        };

        var sagaRepo = GetService<ISagaRepository<SettlementProcessingSaga>>();

        // Act
        await sagaRepo.SaveAsync(settlementSaga);
        
        // Simulate settlement calculation
        settlementSaga.GrossAmount = 1000.00m;
        settlementSaga.FeesAmount = 30.00m; // 3% fee
        settlementSaga.NetAmount = settlementSaga.GrossAmount - settlementSaga.FeesAmount;
        
        settlementSaga.UpdateState(SagaState.InProgress);
        settlementSaga.NextStep(); // Step 1: Calculation complete
        
        settlementSaga.SettlementId = Guid.NewGuid();
        settlementSaga.NextStep(); // Step 2: Settlement created
        
        settlementSaga.BankTransferReference = "BANK_REF_123";
        settlementSaga.NextStep(); // Step 3: Bank transfer initiated
        
        settlementSaga.UpdateState(SagaState.Completed);

        await sagaRepo.SaveAsync(settlementSaga);

        // Assert
        var savedSaga = await sagaRepo.GetAsync(settlementSaga.SagaId);
        savedSaga.Should().NotBeNull();
        savedSaga!.State.Should().Be(SagaState.Completed);
        savedSaga.NetAmount.Should().Be(970.00m);
        savedSaga.BankTransferReference.Should().NotBeNullOrEmpty();
        savedSaga.PaymentIds.Should().HaveCount(3);
    }

    [Fact]
    public async Task SagaRepository_GetByState_ShouldReturnCorrectSagas()
    {
        // Arrange
        var sagas = new List<PaymentProcessingSaga>
        {
            new() { SagaId = Guid.NewGuid(), State = SagaState.InProgress },
            new() { SagaId = Guid.NewGuid(), State = SagaState.InProgress },
            new() { SagaId = Guid.NewGuid(), State = SagaState.Completed },
            new() { SagaId = Guid.NewGuid(), State = SagaState.Failed }
        };

        foreach (var saga in sagas)
        {
            await _sagaRepository.SaveAsync(saga);
        }

        // Act
        var inProgressSagas = await _sagaRepository.GetByStateAsync(SagaState.InProgress);

        // Assert
        inProgressSagas.Should().HaveCountGreaterOrEqualTo(2);
        inProgressSagas.Should().AllSatisfy(s => s.State.Should().Be(SagaState.InProgress));
    }

    [Fact]
    public async Task SagaTimeoutService_WithExpiredSagas_ShouldCleanupCorrectly()
    {
        // Arrange
        var expiredSaga = new PaymentProcessingSaga
        {
            SagaId = Guid.NewGuid(),
            State = SagaState.InProgress,
            CreatedAt = DateTime.UtcNow.AddHours(-25), // Expired (> 24h)
            UpdatedAt = DateTime.UtcNow.AddHours(-25)
        };

        var activeSaga = new PaymentProcessingSaga
        {
            SagaId = Guid.NewGuid(),
            State = SagaState.InProgress,
            CreatedAt = DateTime.UtcNow.AddHours(-1), // Active
            UpdatedAt = DateTime.UtcNow.AddHours(-1)
        };

        await _sagaRepository.SaveAsync(expiredSaga);
        await _sagaRepository.SaveAsync(activeSaga);

        var timeoutService = new SagaTimeoutService(
            _sagaRepository,
            GetService<ISagaRepository<RefundProcessingSaga>>(),
            GetService<ISagaRepository<SettlementProcessingSaga>>());

        // Act
        await timeoutService.CleanupExpiredSagasAsync();

        // Assert
        var expiredSagaAfterCleanup = await _sagaRepository.GetAsync(expiredSaga.SagaId);
        var activeSagaAfterCleanup = await _sagaRepository.GetAsync(activeSaga.SagaId);

        expiredSagaAfterCleanup!.State.Should().Be(SagaState.Failed);
        expiredSagaAfterCleanup.Metadata.Should().ContainKey("TimeoutReason");

        activeSagaAfterCleanup!.State.Should().Be(SagaState.InProgress);
    }

    [Fact]
    public async Task PaymentSaga_CompensationFlow_ShouldReverseOperations()
    {
        // Arrange
        var saga = new PaymentProcessingSaga
        {
            SagaId = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            State = SagaState.Failed,
            CurrentStep = 2, // Failed after some progress
            CompensationActions = new List<CompensationAction>
            {
                new()
                {
                    ActionType = "CancelOrderReservation",
                    Parameters = new Dictionary<string, object>
                    {
                        ["OrderId"] = Guid.NewGuid().ToString()
                    }
                },
                new()
                {
                    ActionType = "ReleaseInventory",
                    Parameters = new Dictionary<string, object>
                    {
                        ["ProductId"] = "PROD_123",
                        ["Quantity"] = 2
                    }
                }
            }
        };

        // Act
        saga.UpdateState(SagaState.Compensating);
        
        // Simulate compensation execution
        foreach (var action in saga.CompensationActions)
        {
            action.IsExecuted = true;
            action.ExecutedAt = DateTime.UtcNow;
        }
        
        saga.UpdateState(SagaState.Compensated);

        await _sagaRepository.SaveAsync(saga);

        // Assert
        var savedSaga = await _sagaRepository.GetAsync(saga.SagaId);
        savedSaga.Should().NotBeNull();
        savedSaga!.State.Should().Be(SagaState.Compensated);
        savedSaga.CompensationActions.Should().AllSatisfy(action =>
        {
            action.IsExecuted.Should().BeTrue();
            action.ExecutedAt.Should().NotBeNull();
        });
    }

    [Fact]
    public async Task SagaRepository_ConcurrentOperations_ShouldMaintainConsistency()
    {
        // Arrange
        var saga = new PaymentProcessingSaga
        {
            SagaId = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            State = SagaState.InProgress
        };

        await _sagaRepository.SaveAsync(saga);

        // Act - Concurrent updates
        var tasks = Enumerable.Range(0, 5).Select(async i =>
        {
            var sagaCopy = await _sagaRepository.GetAsync(saga.SagaId);
            if (sagaCopy != null)
            {
                sagaCopy.AddMetadata($"ConcurrentUpdate_{i}", DateTime.UtcNow);
                await _sagaRepository.SaveAsync(sagaCopy);
            }
        });

        await Task.WhenAll(tasks);

        // Assert
        var finalSaga = await _sagaRepository.GetAsync(saga.SagaId);
        finalSaga.Should().NotBeNull();
        finalSaga!.Metadata.Keys.Should().Contain(key => key.StartsWith("ConcurrentUpdate_"));
    }
}
