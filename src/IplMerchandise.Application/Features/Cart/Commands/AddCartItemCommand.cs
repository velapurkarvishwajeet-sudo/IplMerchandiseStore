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
    private readonly IIdempotencyRepository _idempotencyRepository;
    private readonly IProductRepository _productRepository;
    private readonly IInventoryRepository _inventoryRepository;

    /// <summary>
    /// Initializes a new instance of the AddCartItemCommandHandler.
    /// </summary>
    public AddCartItemCommandHandler(
        ICartRepository cartRepository,
        IIdempotencyRepository idempotencyRepository,
        IProductRepository productRepository,
        IInventoryRepository inventoryRepository)
    {
        ArgumentNullException.ThrowIfNull(cartRepository);
        ArgumentNullException.ThrowIfNull(idempotencyRepository);
        ArgumentNullException.ThrowIfNull(productRepository);
        ArgumentNullException.ThrowIfNull(inventoryRepository);
        _cartRepository = cartRepository;
        _idempotencyRepository = idempotencyRepository;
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

        var cart = await _cartRepository.GetByCustomerIdAsync(command.CustomerId, cancellationToken);

        var fingerprint = $"add|{command.FranchiseId}|{command.ProductId}|{command.VariantId}|{command.Quantity}";
        var existingMutation = await CartMutationIdempotency.GetExistingAsync(
            _idempotencyRepository,
            command.CustomerId,
            command.RequestId,
            fingerprint,
            cancellationToken);
        if (existingMutation?.Status == IplMerchandise.Domain.Enums.IdempotencyStatus.Completed)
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
        if (variant.EditionSize.HasValue && command.Quantity > 1)
            throw new InvalidOperationException("Limited-edition items are limited to 1 per cart. Please reduce the quantity to 1.");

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
            if (isNewCart)
                await _cartRepository.AddAsync(cart, cancellationToken);
            else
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
