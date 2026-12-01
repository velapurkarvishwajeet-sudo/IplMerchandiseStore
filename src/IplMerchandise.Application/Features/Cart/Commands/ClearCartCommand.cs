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
    ICartMutationLock cartMutationLock)
{
    private readonly ICartRepository _cartRepository =
        cartRepository ?? throw new ArgumentNullException(nameof(cartRepository));
    private readonly ICartMutationLock _cartMutationLock =
        cartMutationLock ?? throw new ArgumentNullException(nameof(cartMutationLock));

    /// <summary>
    /// Removes all items from the customer's cart.
    /// </summary>
    public async Task Handle(
        ClearCartCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.CustomerId);

        await using var mutationLock = await _cartMutationLock.AcquireAsync(
            command.CustomerId,
            cancellationToken);
        var cart = await _cartRepository.GetByCustomerIdAsync(
            command.CustomerId,
            cancellationToken);

        if (cart is null)
            throw new InvalidOperationException("Customer cart was not found.");

        const string fingerprint = "clear";
        if (!string.IsNullOrWhiteSpace(command.RequestId) && cart.HasMutation(command.RequestId, fingerprint))
            return;
        if (command.ExpectedETag is not null &&
            !CartETag.Matches(cart.ETag, command.ExpectedETag))
            throw new StaleWriteException("The cart ETag is stale; reload the cart before retrying.");

        cart.Clear();
        if (!string.IsNullOrWhiteSpace(command.RequestId))
            cart.RecordMutation(command.RequestId, fingerprint);

        await _cartRepository.SaveAsync(cart, cancellationToken);
    }
}
