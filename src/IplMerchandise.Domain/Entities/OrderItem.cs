
namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents an immutable product and pricing snapshot within an order.
/// </summary>
public sealed class OrderItem
{
    /// <summary>
    /// Gets the order item identifier.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the franchise identifier.
    /// </summary>
    public string FranchiseId { get; }

    /// <summary>
    /// Gets the product identifier.
    /// </summary>
    public string ProductId { get; }

    /// <summary>
    /// Gets the product name captured at checkout.
    /// </summary>
    public string ProductName { get; }

    /// <summary>
    /// Gets the product variant identifier.
    /// </summary>
    public string VariantId { get; }

    /// <summary>
    /// Gets the variant SKU captured at checkout.
    /// </summary>
    public string SKU { get; }

    /// <summary>
    /// Gets the variant size captured at checkout.
    /// </summary>
    public string Size { get; }

    /// <summary>
    /// Gets the ordered quantity.
    /// </summary>
    public int Quantity { get; }

    /// <summary>
    /// Gets the unit price captured at checkout.
    /// </summary>
    public decimal UnitPrice { get; }

    /// <summary>
    /// Gets the total price for this order item.
    /// </summary>
    public decimal TotalPrice => UnitPrice * Quantity;

    /// <summary>
    /// Initializes an immutable order item snapshot.
    /// </summary>
    public OrderItem(
        string franchiseId,
        string productId,
        string productName,
        string variantId,
        string sku,
        string size,
        int quantity,
        decimal unitPrice)
        : this(
            Guid.NewGuid().ToString(),
            franchiseId,
            productId,
            productName,
            variantId,
            sku,
            size,
            quantity,
            unitPrice)
    {
    }

    private OrderItem(
        string id,
        string franchiseId,
        string productId,
        string productName,
        string variantId,
        string sku,
        string size,
        int quantity,
        decimal unitPrice)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);
        ArgumentException.ThrowIfNullOrWhiteSpace(productName);
        ArgumentException.ThrowIfNullOrWhiteSpace(variantId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentException.ThrowIfNullOrWhiteSpace(size);

        if (quantity < 1 || quantity > 10)
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Order item quantity must be between 1 and 10.");

        if (unitPrice <= 0 || decimal.Round(unitPrice, 2) != unitPrice)
            throw new ArgumentOutOfRangeException(
                nameof(unitPrice),
                "Unit price must be greater than zero and have at most two decimal places.");

        Id = id.Trim();
        FranchiseId = franchiseId.Trim();
        ProductId = productId.Trim();
        ProductName = productName.Trim();
        VariantId = variantId.Trim();
        SKU = sku.Trim();
        Size = size.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    /// <summary>
    /// Restores an order item using its existing identifier.
    /// </summary>
    public static OrderItem Restore(
        string id,
        string franchiseId,
        string productId,
        string productName,
        string variantId,
        string sku,
        string size,
        int quantity,
        decimal unitPrice)
    {
        return new OrderItem(
            id,
            franchiseId,
            productId,
            productName,
            variantId,
            sku,
            size,
            quantity,
            unitPrice);
    }
}
