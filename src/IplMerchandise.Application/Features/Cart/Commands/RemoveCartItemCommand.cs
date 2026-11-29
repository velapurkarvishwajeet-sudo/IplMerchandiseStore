using IplMerchandise.Application.Abstractions.Persistence;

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
public sealed class RemoveCartItemCommandHandler
{
    private readonly ICartRepository _cartRepository;
    private readonly ICartMutationLock _cartMutationLock;

    /// <summary>
    /// Initializes a new instance of the RemoveCartItemCommandHandler.
    /// </summary>
    public RemoveCartItemCommandHandler(
        ICartRepository cartRepository,
        ICartMutationLock cartMutationLock)
    {
        ArgumentNullException.ThrowIfNull(cartRepository);
        ArgumentNullException.ThrowIfNull(cartMutationLock);
        _cartRepository = cartRepository;
        _cartMutationLock = cartMutationLock;
    }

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

        await using var mutationLock = await _cartMutationLock.AcquireAsync(
            command.CustomerId,
            cancellationToken);
        var cart = await _cartRepository.GetByCustomerIdAsync(
            command.CustomerId,
            cancellationToken);

        if (cart is null)
            throw new InvalidOperationException("Customer cart was not found.");

        var fingerprint = $"remove|{command.VariantId}";
        if (!string.IsNullOrWhiteSpace(command.RequestId) && cart.HasMutation(command.RequestId, fingerprint))
            return;
        if (command.ExpectedETag is not null &&
            !CartETag.Matches(cart.ETag, command.ExpectedETag))
            throw new StaleWriteException("The cart ETag is stale; reload the cart before retrying.");

        cart.RemoveItem(command.VariantId);
        if (!string.IsNullOrWhiteSpace(command.RequestId))
            cart.RecordMutation(command.RequestId, fingerprint);

        await _cartRepository.SaveAsync(cart, cancellationToken);
    }
}
