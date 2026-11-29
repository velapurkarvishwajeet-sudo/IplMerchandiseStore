using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Application.Features.Orders.Commands;

/// <summary>Requests reconciliation of incomplete checkout operations.</summary>
public sealed record ReconcileCheckoutCommand();

/// <summary>Reconciles processing and failed durable checkout state.</summary>
public sealed class ReconcileCheckoutCommandHandler(
    IIdempotencyRepository idempotencyRepository,
    IOrderRepository orderRepository,
    IInventoryReservationRepository reservationRepository,
    ICartRepository cartRepository,
    ICartMutationLock cartMutationLock)
{
    /// <summary>Releases orphaned reservations and recovers interrupted completed checkouts.</summary>
    public async Task<int> Handle(ReconcileCheckoutCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var incomplete = await idempotencyRepository.GetIncompleteAsync(cancellationToken);
        var reconciledCount = 0;

        foreach (var record in incomplete)
        {
            if (string.IsNullOrWhiteSpace(record.ResourceId))
            {
                if (record.Status == IdempotencyStatus.Processing)
                {
                    record.Fail();
                    await idempotencyRepository.SaveAsync(record, cancellationToken);
                    reconciledCount++;
                }
                continue;
            }

            await using var mutationLock = await cartMutationLock.AcquireAsync(
                record.CustomerId,
                cancellationToken);
            var order = await orderRepository.GetByIdAsync(record.CustomerId, record.ResourceId, cancellationToken);

            if (record.Status == IdempotencyStatus.Processing && order is not null)
            {
                var activeReservations = await reservationRepository.GetByOrderIdAsync(order.Id, cancellationToken);
                foreach (var reservation in activeReservations.Where(item => item.Status == InventoryReservationStatus.Reserved))
                {
                    if (order.Status == OrderStatus.Cancelled)
                        await reservationRepository.ReleaseAsync(reservation, cancellationToken);
                    else
                        await reservationRepository.CommitAsync(reservation, cancellationToken);
                }

                var cart = await cartRepository.GetByCustomerIdAsync(record.CustomerId, cancellationToken);
                cart?.Clear();
                if (cart is not null)
                    await cartRepository.SaveAsync(cart, cancellationToken);

                record.Complete(order.Id);
                await idempotencyRepository.SaveAsync(record, cancellationToken);
                reconciledCount++;
                continue;
            }

            var reservations = await reservationRepository.GetByOrderIdAsync(record.ResourceId, cancellationToken);
            foreach (var reservation in reservations.Where(item => item.Status == InventoryReservationStatus.Reserved))
                await reservationRepository.ReleaseAsync(reservation, cancellationToken);

            if (record.Status == IdempotencyStatus.Processing)
            {
                record.Fail(record.ResourceId);
                await idempotencyRepository.SaveAsync(record, cancellationToken);
            }

            if (order is not null)
            {
                try
                {
                    order.Cancel();
                    await orderRepository.SaveAsync(order, order.StatusHistory, cancellationToken);
                }
                catch (InvalidOperationException)
                {
                    // A shipped or delivered order is no longer cancellable, but active reservations should already be reconciled.
                }
            }

            reconciledCount++;
        }

        return reconciledCount;
    }
}
