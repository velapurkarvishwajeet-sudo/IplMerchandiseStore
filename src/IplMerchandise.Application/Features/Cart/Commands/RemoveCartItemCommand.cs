namespace IplMerchandise.Application.Features.Cart.Commands;

/// <summary>
/// Represents a request to remove a product variant from a cart.
/// </summary>
public sealed record RemoveCartItemCommand(
    string CustomerId,
    string VariantId,
    string? RequestId = null,
    string? ExpectedETag = null);

/// <summary>
/// Handles removing product variants from customer carts.
/// </summary>
public sealed class RemoveCartItemCommandHandler(
    ICartRepository cartRepository,
    IIdempotencyRepository idempotencyRepository)
{
    private readonly ICartRepository _cartRepository =
        cartRepository ?? throw new ArgumentNullException(nameof(cartRepository));
    private readonly IIdempotencyRepository _idempotencyRepository =
        idempotencyRepository ?? throw new ArgumentNullException(nameof(idempotencyRepository));

    /// <summary>
    /// Removes a product variant from the customer's cart.
    /// </summary>
    public async Task Handle(
        RemoveCartItemCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.CustomerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.VariantId);

        var cart = await _cartRepository.GetByCustomerIdAsync(
            command.CustomerId,
            cancellationToken);

        if (cart is null)
            throw new InvalidOperationException("Customer cart was not found.");

        var fingerprint = $"remove|{command.VariantId}";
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

        cart.RemoveItem(command.VariantId);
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
