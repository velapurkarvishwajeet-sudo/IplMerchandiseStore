
using IplMerchandise.Application.Abstractions.Persistence;
using CartEntity = IplMerchandise.Domain.Entities.Cart;

namespace IplMerchandise.Application.Features.Cart.Commands;

/// <summary>
/// Represents a request to add a product variant to a customer's cart.
/// </summary>
public sealed record AddCartItemCommand(
    string CustomerId,
    string FranchiseId,
    string ProductId,
    string VariantId,
    int Quantity,
    string? RequestId = null,
    string? ExpectedETag = null,
    bool RequireCartMissing = false);

/// <summary>
/// Handles adding product variants to customer carts.
/// </summary>
public sealed class AddCartItemCommandHandler
{
    private readonly ICartRepository _cartRepository;
    private readonly ICartMutationLock _cartMutationLock;
    private readonly IProductRepository _productRepository;
    private readonly IInventoryRepository _inventoryRepository;

    /// <summary>
    /// Initializes a new instance of the AddCartItemCommandHandler.
    /// </summary>
    public AddCartItemCommandHandler(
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
    /// Adds a product variant to the customer's cart after validating product and stock.
    /// </summary>
    public async Task Handle(
        AddCartItemCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.CustomerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.FranchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.ProductId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.VariantId);

        await using var mutationLock = await _cartMutationLock.AcquireAsync(
            command.CustomerId,
            cancellationToken);
        var cart = await _cartRepository.GetByCustomerIdAsync(command.CustomerId, cancellationToken);
        var fingerprint = $"add|{command.FranchiseId}|{command.ProductId}|{command.VariantId}|{command.Quantity}";
        if (!string.IsNullOrWhiteSpace(command.RequestId) && cart?.HasMutation(command.RequestId, fingerprint) == true)
            return;

        if (command.RequireCartMissing && cart is not null)
            throw new StaleWriteException("The cart already exists; reload it and retry with its current ETag.");
        if (command.ExpectedETag is not null &&
            !CartETag.Matches(cart?.ETag, command.ExpectedETag))
            throw new StaleWriteException("The cart ETag is stale; reload the cart before retrying.");

        var products = await _productRepository.GetByFranchiseAsync(
            command.FranchiseId,
            true,
            cancellationToken);

        var product = products.FirstOrDefault(
            item => item.Id == command.ProductId && item.IsActive);

        if (product is null)
            throw new InvalidOperationException(
                "The requested product was not found or is inactive.");

        var variant = product.Variants.FirstOrDefault(
            item => item.Id == command.VariantId && item.IsActive);

        if (variant is null)
            throw new InvalidOperationException(
                "The requested product variant was not found or is inactive.");

        var inventory = await _inventoryRepository.GetByProductAndVariantAsync(
            command.FranchiseId,
            command.ProductId,
            command.VariantId,
            cancellationToken);

        if (inventory is null)
            throw new InvalidOperationException(
                "Inventory was not found for the requested product variant.");

        var isNewCart = cart is null;
        cart ??= new CartEntity(command.CustomerId);

        cart.AddItem(
            command.FranchiseId,
            product.Id,
            variant.Id,
            command.Quantity,
            product.Price,
            inventory.SellableQuantity);

        if (!string.IsNullOrWhiteSpace(command.RequestId))
            cart.RecordMutation(command.RequestId, fingerprint);

        if (isNewCart)
        {
            try
            {
                await _cartRepository.AddAsync(cart, cancellationToken);
            }
            catch (InvalidOperationException exception) when (command.RequireCartMissing)
            {
                throw new StaleWriteException("The cart was created concurrently; reload it and retry with its current ETag.", exception);
            }
        }
        else
        {
            await _cartRepository.SaveAsync(cart, cancellationToken);
        }
    }
}
