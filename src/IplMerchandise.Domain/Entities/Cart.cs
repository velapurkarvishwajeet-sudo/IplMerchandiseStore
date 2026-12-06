
namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents a customer's shopping cart.
/// </summary>
public sealed class Cart
{
    private readonly List<CartItem> _items = [];

    /// <summary>
    /// Initializes a new instance of the Cart class.
    /// </summary>
    public Cart(string customerId)
    {
        if (string.IsNullOrWhiteSpace(customerId))
            throw new ArgumentException(
                "Customer ID is required.",
                nameof(customerId));

        Id = customerId;
        CustomerId = customerId;
        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    /// <summary>
    /// Gets the cart identifier.
    /// </summary>
    public string Id { get; private set; }

    /// <summary>
    /// Gets the customer identifier.
    /// </summary>
    public string CustomerId { get; private set; }

    /// <summary>
    /// Gets the cart items.
    /// </summary>
    public IReadOnlyCollection<CartItem> Items => _items.AsReadOnly();

    /// <summary>
    /// Gets the cart creation timestamp in UTC.
    /// </summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>
    /// Gets the last cart update timestamp in UTC.
    /// </summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Gets the persistence ETag used for conditional writes.</summary>
    public string? ETag { get; private set; }

    /// <summary>Gets the checkout idempotency key currently holding this cart, if any.</summary>
    public string? CheckoutIdempotencyKey { get; private set; }

    /// <summary>Sets the persistence ETag returned by Cosmos DB after a successful write.</summary>
    public void SetETag(string? etag) => ETag = etag;

    /// <summary>
    /// Gets the total number of product units in the cart.
    /// </summary>
    public int TotalQuantity => _items.Sum(item => item.Quantity);

    /// <summary>
    /// Gets the total value of the cart using captured unit prices.
    /// </summary>
    public decimal TotalAmount =>
        _items.Sum(item => item.UnitPriceAtAdd * item.Quantity);

    /// <summary>
    /// Adds a product variant to the cart if it is not already present.
    /// </summary>
    public void AddItem(
        string productId,
        string variantId,
        int quantity,
        decimal unitPriceAtAdd,
        int availableQuantityAtAdd)
    {
        AddItem(string.Empty, productId, variantId, quantity, unitPriceAtAdd, availableQuantityAtAdd);
    }

    /// <summary>
    /// Adds a franchise-owned product variant to the cart.
    /// </summary>
    public void AddItem(
        string franchiseId,
        string productId,
        string variantId,
        int quantity,
        decimal unitPriceAtAdd,
        int availableQuantityAtAdd)
    {
        EnsureNotClaimedForCheckout();
        if (string.IsNullOrWhiteSpace(productId))
            throw new ArgumentException("Product ID is required.", nameof(productId));

        if (string.IsNullOrWhiteSpace(variantId))
            throw new ArgumentException("Variant ID is required.", nameof(variantId));

        var existingItem = _items.FirstOrDefault(
            item => item.VariantId == variantId);

        if (existingItem is not null)
        {
            if (existingItem.ProductId != productId)
                throw new InvalidOperationException(
                    "The variant does not belong to the specified product.");

            throw new InvalidOperationException(
                "This item variant already exists in the cart.");
        }

        var item = new CartItem(
            franchiseId,
            productId,
            variantId,
            quantity,
            unitPriceAtAdd,
            availableQuantityAtAdd);

        _items.Add(item);
        UpdateTimestamp();
    }

    /// <summary>
    /// Updates the quantity of an existing cart item.
    /// </summary>
    public void UpdateItemQuantity(string variantId, int quantity)
    {
        EnsureNotClaimedForCheckout();
        var item = GetItem(variantId);

        item.UpdateQuantity(quantity);

        UpdateTimestamp();
    }

    /// <summary>
    /// Removes a product variant from the cart.
    /// </summary>
    public void RemoveItem(string variantId)
    {
        EnsureNotClaimedForCheckout();
        var item = GetItem(variantId);

        _items.Remove(item);

        UpdateTimestamp();
    }

    /// <summary>
    /// Removes all items from the cart.
    /// </summary>
    public void Clear()
    {
        EnsureNotClaimedForCheckout();
        if (_items.Count == 0)
            return;

        _items.Clear();

        UpdateTimestamp();
    }

    /// <summary>Claims the cart for a checkout until it is completed or released.</summary>
    public void ClaimForCheckout(string idempotencyKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);

        if (idempotencyKey.Length > 128)
            throw new ArgumentOutOfRangeException(nameof(idempotencyKey), "Idempotency keys cannot exceed 128 characters.");

        var normalizedKey = idempotencyKey.Trim();

        if (CheckoutIdempotencyKey is not null &&
            !string.Equals(CheckoutIdempotencyKey, normalizedKey, StringComparison.Ordinal))
            throw new InvalidOperationException("The cart is already being checked out.");

        CheckoutIdempotencyKey = normalizedKey;
        UpdateTimestamp();
    }

    /// <summary>Completes the owning checkout and removes the cart's ordered items.</summary>
    public void CompleteCheckout(string idempotencyKey)
    {
        EnsureCheckoutOwner(idempotencyKey);
        _items.Clear();
        CheckoutIdempotencyKey = null;
        UpdateTimestamp();
    }

    /// <summary>Releases a checkout claim without changing the cart items.</summary>
    public void ReleaseCheckoutClaim(string idempotencyKey)
    {
        EnsureCheckoutOwner(idempotencyKey);
        CheckoutIdempotencyKey = null;
        UpdateTimestamp();
    }

    /// <summary>
    /// Restores a cart from persisted data.
    /// </summary>
    public static Cart Restore(
        string id,
        string customerId,
        DateTime createdAtUtc,
        DateTime updatedAtUtc,
        IEnumerable<CartItem> items,
        string? etag = null,
        string? checkoutIdempotencyKey = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Cart ID is required.", nameof(id));

        ArgumentNullException.ThrowIfNull(items);

        var cart = new Cart(customerId)
        {
            Id = id,
            CreatedAtUtc = createdAtUtc,
            UpdatedAtUtc = updatedAtUtc,
            ETag = etag,
            CheckoutIdempotencyKey = checkoutIdempotencyKey
        };

        cart._items.AddRange(items);
        return cart;
    }

    private void EnsureNotClaimedForCheckout()
    {
        if (CheckoutIdempotencyKey is not null)
            throw new InvalidOperationException("The cart is being checked out and cannot be changed.");
    }

    private void EnsureCheckoutOwner(string idempotencyKey)
    {
        if (!string.Equals(CheckoutIdempotencyKey, idempotencyKey, StringComparison.Ordinal))
            throw new InvalidOperationException("The checkout does not own this cart claim.");
    }

    private CartItem GetItem(string variantId)
    {
        if (string.IsNullOrWhiteSpace(variantId))
            throw new ArgumentException(
                "Variant ID is required.",
                nameof(variantId));

        return _items.FirstOrDefault(
            item => item.VariantId == variantId)
            ?? throw new KeyNotFoundException(
                "The requested product variant was not found in the cart.");
    }

    private void UpdateTimestamp()
    {
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
