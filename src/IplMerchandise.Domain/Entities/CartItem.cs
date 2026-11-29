namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents a product variant added to a customer's cart.
/// </summary>
public sealed class CartItem
{
    /// <summary>
    /// Initializes a new instance of the CartItem class.
    /// </summary>
    public CartItem(
        string productId,
        string variantId,
        int quantity,
        decimal unitPriceAtAdd,
        int availableQuantityAtAdd)
        : this(
            string.Empty,
            productId,
            variantId,
            quantity,
            unitPriceAtAdd,
            availableQuantityAtAdd)
    {
    }

    /// <summary>
    /// Initializes a cart item with its franchise identifier.
    /// </summary>
    public CartItem(
        string franchiseId,
        string productId,
        string variantId,
        int quantity,
        decimal unitPriceAtAdd,
        int availableQuantityAtAdd)
    {
        if (string.IsNullOrWhiteSpace(productId))
            throw new ArgumentException("Product ID is required.", nameof(productId));

        if (string.IsNullOrWhiteSpace(variantId))
            throw new ArgumentException("Variant ID is required.", nameof(variantId));

        ValidateQuantity(quantity);

        if (unitPriceAtAdd <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(unitPriceAtAdd),
                "Unit price must be greater than zero.");

        if (availableQuantityAtAdd < 0)
            throw new ArgumentOutOfRangeException(
                nameof(availableQuantityAtAdd),
                "Available quantity cannot be negative.");

        if (availableQuantityAtAdd == 0)
            throw new InvalidOperationException(
                "The product variant is out of stock.");

        if (quantity > availableQuantityAtAdd)
            throw new InvalidOperationException(
                "Requested quantity exceeds available stock.");

        Id = Guid.NewGuid().ToString();
        FranchiseId = string.IsNullOrWhiteSpace(franchiseId)
            ? string.Empty
            : franchiseId.Trim();
        ProductId = productId;
        VariantId = variantId;
        Quantity = quantity;
        UnitPriceAtAdd = unitPriceAtAdd;
        AvailableQuantityAtAdd = availableQuantityAtAdd;
    }

    /// <summary>
    /// Gets the cart item identifier.
    /// </summary>
    public string Id { get; private set; }

    /// <summary>
    /// Gets the product identifier.
    /// </summary>
    public string ProductId { get; private set; }

    /// <summary>
    /// Gets the owning franchise identifier.
    /// </summary>
    public string FranchiseId { get; private set; }

    /// <summary>
    /// Gets the product variant identifier.
    /// </summary>
    public string VariantId { get; private set; }

    /// <summary>
    /// Gets the requested quantity.
    /// </summary>
    public int Quantity { get; private set; }

    /// <summary>
    /// Gets the unit price captured when the item was added.
    /// </summary>
    public decimal UnitPriceAtAdd { get; private set; }

    /// <summary>
    /// Gets the available stock captured when the item was added.
    /// </summary>
    public int AvailableQuantityAtAdd { get; private set; }

    /// <summary>
    /// Updates the quantity of the cart item.
    /// </summary>
    public void UpdateQuantity(int quantity)
    {
        ValidateQuantity(quantity);

        if (quantity > AvailableQuantityAtAdd)
            throw new InvalidOperationException(
                "Requested quantity exceeds the available stock snapshot.");

        Quantity = quantity;
    }

    /// <summary>
    /// Increases the cart item quantity.
    /// </summary>
    public void RefreshAvailableQuantity(int availableQuantity)
    {
        if (availableQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(availableQuantity));
        AvailableQuantityAtAdd = availableQuantity;
    }

    public void IncreaseQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Quantity increment must be greater than zero.");

        UpdateQuantity(Quantity + quantity);
    }

    /// <summary>
    /// Restores a cart item from persisted data.
    /// </summary>
    public static CartItem Restore(
        string id,
        string productId,
        string variantId,
        int quantity,
        decimal unitPriceAtAdd,
        int availableQuantityAtAdd)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Cart item ID is required.", nameof(id));

        var item = new CartItem(
            string.Empty,
            productId,
            variantId,
            quantity,
            unitPriceAtAdd,
            availableQuantityAtAdd);

        item.Id = id;

        return item;
    }

    /// <summary>
    /// Restores a cart item including its franchise identifier.
    /// </summary>
    public static CartItem Restore(
        string id,
        string franchiseId,
        string productId,
        string variantId,
        int quantity,
        decimal unitPriceAtAdd,
        int availableQuantityAtAdd)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Cart item ID is required.", nameof(id));

        var item = new CartItem(
            franchiseId,
            productId,
            variantId,
            quantity,
            unitPriceAtAdd,
            availableQuantityAtAdd);

        item.Id = id;
        return item;
    }

    private static void ValidateQuantity(int quantity)
    {
        if (quantity < 1 || quantity > 10)
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Quantity must be between 1 and 10.");
    }
}
