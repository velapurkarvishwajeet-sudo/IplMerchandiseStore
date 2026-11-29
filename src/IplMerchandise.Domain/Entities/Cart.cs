
namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents a customer's shopping cart.
/// </summary>
public sealed class Cart
{
    private readonly List<CartItem> _items = [];
    private readonly Dictionary<string, string> _mutationFingerprints = new(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the Cart class.
    /// </summary>
    public Cart(string customerId)
    {
        if (string.IsNullOrWhiteSpace(customerId))
            throw new ArgumentException(
                "Customer ID is required.",
                nameof(customerId));

        Id = Guid.NewGuid().ToString();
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

    /// <summary>Gets the processed client mutation IDs and their request fingerprints.</summary>
    public IReadOnlyDictionary<string, string> MutationFingerprints => _mutationFingerprints;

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

    /// <summary>Gets the request ID recorded by the current mutation, if any.</summary>
    public string? LatestMutationRequestId { get; private set; }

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
    /// Adds a product variant to the cart or increases its existing quantity.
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
        if (string.IsNullOrWhiteSpace(productId))
            throw new ArgumentException("Product ID is required.", nameof(productId));

        if (string.IsNullOrWhiteSpace(variantId))
            throw new ArgumentException("Variant ID is required.", nameof(variantId));

        var existingItem = _items.FirstOrDefault(
            item => item.VariantId == variantId);

        if (existingItem is not null)
        {
            existingItem.RefreshAvailableQuantity(availableQuantityAtAdd);
            if (existingItem.ProductId != productId)
                throw new InvalidOperationException(
                    "The variant does not belong to the specified product.");

            existingItem.IncreaseQuantity(quantity);
        }
        else
        {
            var item = new CartItem(
                franchiseId,
                productId,
                variantId,
                quantity,
                unitPriceAtAdd,
                availableQuantityAtAdd);

            _items.Add(item);
        }

        UpdateTimestamp();
    }

    /// <summary>
    /// Updates the quantity of an existing cart item.
    /// </summary>
    public void UpdateItemQuantity(string variantId, int quantity)
    {
        var item = GetItem(variantId);

        item.UpdateQuantity(quantity);

        UpdateTimestamp();
    }

    /// <summary>
    /// Removes a product variant from the cart.
    /// </summary>
    public void RemoveItem(string variantId)
    {
        var item = GetItem(variantId);

        _items.Remove(item);

        UpdateTimestamp();
    }

    /// <summary>
    /// Removes all items from the cart.
    /// </summary>
    public bool HasMutation(string requestId, string fingerprint)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestId);
        if (requestId.Length > 128)
            throw new ArgumentOutOfRangeException(nameof(requestId), "Request IDs cannot exceed 128 characters.");
        ArgumentException.ThrowIfNullOrWhiteSpace(fingerprint);
        if (!_mutationFingerprints.TryGetValue(requestId, out var savedFingerprint))
            return false;
        if (!string.Equals(savedFingerprint, fingerprint, StringComparison.Ordinal))
            throw new InvalidOperationException("The request ID was already used with a different cart mutation.");
        return true;
    }

    /// <summary>Records a client request ID and its immutable mutation fingerprint.</summary>
    public void RecordMutation(string requestId, string fingerprint)
    {
        if (HasMutation(requestId, fingerprint))
            return;
        _mutationFingerprints.Add(requestId, fingerprint);
        LatestMutationRequestId = requestId;
    }

    public void Clear()
    {
        if (_items.Count == 0)
            return;

        _items.Clear();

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
        IReadOnlyDictionary<string, string>? mutationFingerprints = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Cart ID is required.", nameof(id));

        ArgumentNullException.ThrowIfNull(items);

        var cart = new Cart(customerId)
        {
            Id = id,
            CreatedAtUtc = createdAtUtc,
            UpdatedAtUtc = updatedAtUtc,
            ETag = etag
        };

        cart._items.AddRange(items);
        if (mutationFingerprints is not null)
        {
            foreach (var mutation in mutationFingerprints)
                cart._mutationFingerprints.Add(mutation.Key, mutation.Value);
        }

        return cart;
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
