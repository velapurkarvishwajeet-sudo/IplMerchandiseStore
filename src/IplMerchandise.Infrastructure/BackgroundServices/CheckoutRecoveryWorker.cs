using IplMerchandise.Application.Features.Orders.Commands;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace IplMerchandise.Infrastructure.BackgroundServices;

/// <summary>Periodically resumes durable checkout workflows after process interruptions.</summary>
public sealed class CheckoutRecoveryWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<CheckoutRecoveryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var handler = scope.ServiceProvider.GetRequiredService<ReconcileCheckoutCommandHandler>();
                var reconciled = await handler.Handle(new ReconcileCheckoutCommand(), stoppingToken);
                if (reconciled > 0)
                    logger.LogInformation("Recovered {CheckoutCount} interrupted checkout workflows.", reconciled);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    "Checkout recovery cycle failed; the next cycle will retry durable workflows. ExceptionType: {ExceptionType}; StackTrace: {StackTrace}",
                    exception.GetType().FullName,
                    exception.StackTrace);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
