using SagaProcessPaymentCommand = BuildingBlocks.Messaging.Events.ProcessPaymentCommand;

namespace Payment.API.Features.ProcessPayment;

public class ProcessPaymentSagaConsumer
    (ISender sender,
    IConfiguration configuration,
    ILogger<ProcessPaymentSagaConsumer> logger)
    : IConsumer<SagaProcessPaymentCommand>
{
    public async Task Consume(ConsumeContext<SagaProcessPaymentCommand> ctx)
    {
        var msg = ctx.Message;

        //1. Giả lập độ trễ mạng cổng thanh toán (1-3 giây đúng spec)
        var delayMs = Random.Shared.Next(1000, 3000);
        await Task.Delay(delayMs, ctx.CancellationToken);

        //2. Tỷ lệ faild có thể config qua appsettings
        var failureRate = configuration.GetValue<double>("PaymentSettings:FailureRate", 0.3);
        var shouldFail = Random.Shared.NextDouble() < failureRate;

        logger.LogInformation(
            "💳 [Saga Payment] Booking={BookingId}, Delay={Delay}ms, SimulateFail={Fail} (Rate={Rate:P0})",
            msg.BookingId, delayMs, shouldFail, failureRate);

        // Tái sử dụng 100% ProcessPaymentCommandHandler (IDempotency 2 lớp + OutBox)!
        await sender.Send(new ProcessPaymentCommand(
            IdempotencyKey: msg.IdempotencyKey,
            BookingId: msg.BookingId,
            CustomerId: msg.CustomerId,
            Amount: msg.Amount,
            Currency: msg.Currency,
            SimulateFailure: shouldFail,
            FailureReason: shouldFail ? "Ngân hàng từ chối giao dịch (Simulated failure rate)" : null), ctx.CancellationToken);
    }
}