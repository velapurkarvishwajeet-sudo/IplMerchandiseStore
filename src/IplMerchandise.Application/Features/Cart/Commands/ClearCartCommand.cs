using IplMerchandise.Application.Abstractions.Persistence;

namespace IplMerchandise.Application.Features.Cart.Commands;

/// <summary>
/// Represents a request to clear all items from a customer's cart.
/// </summary>
public sealed record ClearCartCommand(string CustomerId, string? RequestId = null, string? ExpectedETag = null);

/// <summary>
/// Handles clearing customer carts.
/// </summary>
public sealed class ClearCartCommandHandler
{
    private readonly ICartRepository _cartRepository;
    private readonly ICartMutationLock _cartMutationLock;

    /// <summary>
    /// Initializes a new instance of the ClearCartCommandHandler.
    /// </summary>
    public ClearCartCommandHandler(
        ICartRepository cartRepository,
        ICartMutationLock cartMutationLock)
    {
        ArgumentNullException.ThrowIfNull(cartRepository);
        ArgumentNullException.ThrowIfNull(cartMutationLock);
        _cartRepository = cartRepository;
        _cartMutationLock = cartMutationLock;
    }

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
