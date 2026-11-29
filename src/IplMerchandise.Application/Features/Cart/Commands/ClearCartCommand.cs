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

    /// <summary>
    /// Initializes a new instance of the ClearCartCommandHandler.
    /// </summary>
    public ClearCartCommandHandler(
        ICartRepository cartRepository)
    {
        ArgumentNullException.ThrowIfNull(cartRepository);
        _cartRepository = cartRepository;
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

        var cart = await _cartRepository.GetByCustomerIdAsync(
            command.CustomerId,
            cancellationToken);

        if (cart is null)
            throw new InvalidOperationException("Customer cart was not found.");

        const string fingerprint = "clear";
        if (!string.IsNullOrWhiteSpace(command.RequestId) && cart.HasMutation(command.RequestId, fingerprint))
            return;
        if (command.ExpectedETag is not null &&
            !string.Equals(cart.ETag, command.ExpectedETag, StringComparison.Ordinal))
            throw new StaleWriteException("The cart ETag is stale; reload the cart before retrying.");

        cart.Clear();
        if (!string.IsNullOrWhiteSpace(command.RequestId))
            cart.RecordMutation(command.RequestId, fingerprint);

        await _cartRepository.SaveAsync(cart, cancellationToken);
    }
}
