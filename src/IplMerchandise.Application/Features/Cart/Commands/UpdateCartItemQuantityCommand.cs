using IplMerchandise.Application.Abstractions.Persistence;

namespace IplMerchandise.Application.Features.Cart.Commands;

/// <summary>
/// Represents a request to update a cart item's quantity.
/// </summary>
public sealed record UpdateCartItemQuantityCommand(
    string CustomerId,
    string VariantId,
    int Quantity,
    string? RequestId = null,
    string? ExpectedETag = null);

/// <summary>
/// Handles cart item quantity updates.
/// </summary>
public sealed class UpdateCartItemQuantityCommandHandler
{
    private readonly ICartRepository _cartRepository;
    private readonly ICartMutationLock _cartMutationLock;
    private readonly IProductRepository _productRepository;
    private readonly IInventoryRepository _inventoryRepository;

    /// <summary>
    /// Initializes a new instance of the UpdateCartItemQuantityCommandHandler.
    /// </summary>
    public UpdateCartItemQuantityCommandHandler(
        ICartRepository cartRepository,
        ICartMutationLock cartMutationLock,
        IProductRepository productRepository,
        IInventoryRepository inventoryRepository)
    {
        ArgumentNullException.ThrowIfNull(cartRepository);
        ArgumentNullException.ThrowIfNull(cartMutationLock);
        ArgumentNullException.ThrowIfNull(productRepository);
        ArgumentNullException.ThrowIfNull(inventoryRepository);
        _cartRepository = cartRepository;
        _cartMutationLock = cartMutationLock;
        _productRepository = productRepository;
        _inventoryRepository = inventoryRepository;
    }

    /// <summary>
    /// Updates the quantity of a product variant in the customer's cart.
    /// </summary>
    public async Task Handle(
        UpdateCartItemQuantityCommand command,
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

        var fingerprint = $"update|{command.VariantId}|{command.Quantity}";
        if (!string.IsNullOrWhiteSpace(command.RequestId) && cart.HasMutation(command.RequestId, fingerprint))
            return;
        if (command.ExpectedETag is not null &&
            !CartETag.Matches(cart.ETag, command.ExpectedETag))
            throw new StaleWriteException("The cart ETag is stale; reload the cart before retrying.");

        var cartItem = cart.Items.FirstOrDefault(item => item.VariantId == command.VariantId)
            ?? throw new KeyNotFoundException("The requested product variant was not found in the cart.");
        if (string.IsNullOrWhiteSpace(cartItem.FranchiseId))
            throw new InvalidOperationException("The cart item is missing franchise information.");
        var product = await _productRepository.GetByIdAsync(cartItem.FranchiseId, cartItem.ProductId, cancellationToken);
        var variant = product?.Variants.FirstOrDefault(item => item.Id == command.VariantId);
        if (product is null || !product.IsActive || variant is null || !variant.IsActive)
            throw new InvalidOperationException("The requested product or variant is unavailable.");
        var inventory = await _inventoryRepository.GetByProductAndVariantAsync(cartItem.FranchiseId, cartItem.ProductId, command.VariantId, cancellationToken);
        if (inventory is null || inventory.SellableQuantity < command.Quantity)
            throw new InvalidOperationException("Requested quantity exceeds current sellable stock.");

        cartItem.RefreshAvailableQuantity(inventory.SellableQuantity);
        cart.UpdateItemQuantity(command.VariantId, command.Quantity);
        if (!string.IsNullOrWhiteSpace(command.RequestId))
            cart.RecordMutation(command.RequestId, fingerprint);

        await _cartRepository.SaveAsync(cart, cancellationToken);
    }
}
