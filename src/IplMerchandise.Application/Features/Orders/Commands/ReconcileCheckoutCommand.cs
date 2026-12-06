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
            await using var workflowLease = await cartMutationLock.AcquireAsync(record.CustomerId, cancellationToken);
            await workflowLease.EnsureValidAsync();

            if (string.IsNullOrWhiteSpace(record.ResourceId))
            {
                if (record.Status == IdempotencyStatus.Processing)
                {
                    record.Fail();
                    await workflowLease.EnsureValidAsync();
                    await idempotencyRepository.SaveAsync(record, cancellationToken);
                    reconciledCount++;
                }
                continue;
            }

            var order = await orderRepository.GetByIdAsync(record.CustomerId, record.ResourceId, cancellationToken);

            if (record.Status == IdempotencyStatus.Processing && order is not null)
            {
                var activeReservations = await reservationRepository.GetByOrderIdAsync(order.Id, cancellationToken);
                foreach (var reservation in activeReservations.Where(item => item.Status == InventoryReservationStatus.Reserved))
                {
                    await workflowLease.EnsureValidAsync();
                    if (order.Status == OrderStatus.Cancelled)
                        await reservationRepository.ReleaseAsync(reservation, cancellationToken);
                    else
                        await reservationRepository.CommitAsync(reservation, cancellationToken);
                }

                var cart = await cartRepository.GetByCustomerIdAsync(record.CustomerId, cancellationToken);
                if (cart is not null &&
                    string.Equals(cart.CheckoutIdempotencyKey, record.IdempotencyKey, StringComparison.Ordinal))
                {
                    if (order.Status != OrderStatus.Cancelled && ETagsMatch(cart.ETag, record.CartETag))
                        cart.CompleteCheckout(record.IdempotencyKey);
                    else
                        cart.ReleaseCheckoutClaim(record.IdempotencyKey);
                    await workflowLease.EnsureValidAsync();
                    await cartRepository.SaveAsync(cart, cancellationToken);
                }

                record.Complete(order.Id);
                await workflowLease.EnsureValidAsync();
                await idempotencyRepository.SaveAsync(record, cancellationToken);
                reconciledCount++;
                continue;
            }

            var reservations = await reservationRepository.GetByOrderIdAsync(record.ResourceId, cancellationToken);
            foreach (var reservation in reservations.Where(item => item.Status == InventoryReservationStatus.Reserved))
            {
                await workflowLease.EnsureValidAsync();
                await reservationRepository.ReleaseAsync(reservation, cancellationToken);
            }

            var uncompletedCart = await cartRepository.GetByCustomerIdAsync(record.CustomerId, cancellationToken);
            if (uncompletedCart is not null &&
                string.Equals(uncompletedCart.CheckoutIdempotencyKey, record.IdempotencyKey, StringComparison.Ordinal))
            {
                uncompletedCart.ReleaseCheckoutClaim(record.IdempotencyKey);
                await workflowLease.EnsureValidAsync();
                await cartRepository.SaveAsync(uncompletedCart, cancellationToken);
            }

            if (record.Status == IdempotencyStatus.Processing)
            {
                record.Fail(record.ResourceId);
                await workflowLease.EnsureValidAsync();
                await idempotencyRepository.SaveAsync(record, cancellationToken);
            }

            if (order is not null)
            {
                try
                {
                    order.Cancel();
                    await workflowLease.EnsureValidAsync();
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

    private static bool ETagsMatch(string? currentETag, string? expectedETag) =>
        !string.IsNullOrWhiteSpace(currentETag) &&
        !string.IsNullOrWhiteSpace(expectedETag) &&
        string.Equals(currentETag.Trim().Trim('"'), expectedETag.Trim().Trim('"'), StringComparison.Ordinal);
}
