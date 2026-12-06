using IplMerchandise.Application.Abstractions.Persistence;

namespace IplMerchandise.Application.Features.Cart.Commands;

/// <summary>
/// Represents a request to clear all items from a customer's cart.
/// </summary>
public sealed record ClearCartCommand(string CustomerId, string? RequestId = null, string? ExpectedETag = null);

/// <summary>
/// Handles clearing customer carts.
/// </summary>
public sealed class ClearCartCommandHandler(
    ICartRepository cartRepository,
    IIdempotencyRepository idempotencyRepository)
{
    private readonly ICartRepository _cartRepository =
        cartRepository ?? throw new ArgumentNullException(nameof(cartRepository));
    private readonly IIdempotencyRepository _idempotencyRepository =
        idempotencyRepository ?? throw new ArgumentNullException(nameof(idempotencyRepository));

    /// <summary>
    /// Removes all items from the customer's cart.
    /// </summary>
    public async Task Handle(
        ClearCartCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.CustomerId);

        var cart = await _cartRepository.GetByCustomerIdAsync(
            command.CustomerId,
            cancellationToken);

        if (cart is null)
            throw new InvalidOperationException("Customer cart was not found.");

        const string fingerprint = "clear";
        var existingMutation = await CartMutationIdempotency.GetExistingAsync(
            _idempotencyRepository,
            command.CustomerId,
            command.RequestId,
            fingerprint,
            cancellationToken);
        if (existingMutation?.Status == IplMerchandise.Domain.Enums.IdempotencyStatus.Completed)
            return;
        if (command.ExpectedETag is not null &&
            !CartETag.Matches(cart.ETag, command.ExpectedETag))
            throw new StaleWriteException("The cart ETag is stale; reload the cart before retrying.");

        cart.Clear();
        var (mutationRecord, alreadyCompleted) = await CartMutationIdempotency.BeginAsync(
            _idempotencyRepository,
            command.CustomerId,
            command.RequestId,
            fingerprint,
            existingMutation,
            cancellationToken);
        if (alreadyCompleted)
            return;

        try
        {
            await _cartRepository.SaveAsync(cart, cancellationToken);
        }
        catch (StaleWriteException)
        {
            await CartMutationIdempotency.FailAsync(_idempotencyRepository, mutationRecord, cancellationToken);
            throw;
        }

        await CartMutationIdempotency.CompleteAsync(
            _idempotencyRepository,
            mutationRecord,
            cart.Id,
            cancellationToken);
    }
}
