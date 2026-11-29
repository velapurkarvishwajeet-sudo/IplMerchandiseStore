using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents an inventory reservation associated with an order.
/// </summary>
public sealed class InventoryReservation
{
    /// <summary>
    /// Gets the unique reservation identifier.
    /// </summary>
    public string Id { get; private set; }

    /// <summary>
    /// Gets the franchise identifier.
    /// </summary>
    public string FranchiseId { get; private set; }

    /// <summary>
    /// Gets the associated order identifier.
    /// </summary>
    public string OrderId { get; private set; }

    /// <summary>
    /// Gets the product identifier.
    /// </summary>
    public string ProductId { get; private set; }

    /// <summary>
    /// Gets the product variant identifier.
    /// </summary>
    public string VariantId { get; private set; }

    /// <summary>
    /// Gets the reserved quantity.
    /// </summary>
    public int Quantity { get; private set; }

    /// <summary>
    /// Gets the current reservation status.
    /// </summary>
    public InventoryReservationStatus Status { get; private set; }

    /// <summary>
    /// Gets the reservation creation timestamp in UTC.
    /// </summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>
    /// Gets the last reservation update timestamp in UTC.
    /// </summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>
    /// Gets the optional reservation expiry timestamp in UTC.
    /// </summary>
    public DateTime? ExpiresAtUtc { get; private set; }

    /// <summary>
    /// Initializes a new inventory reservation.
    /// </summary>
    public InventoryReservation(
        string id,
        string franchiseId,
        string orderId,
        string variantId,
        int quantity,
        DateTime? expiresAtUtc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(orderId);
        ArgumentException.ThrowIfNullOrWhiteSpace(variantId);

        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));

        if (expiresAtUtc.HasValue &&
            expiresAtUtc.Value.Kind != DateTimeKind.Utc)
            throw new ArgumentException(
                "Expiry timestamp must be UTC.",
                nameof(expiresAtUtc));

        Id = id.Trim();
        FranchiseId = franchiseId.Trim();
        ProductId = string.Empty;
        OrderId = orderId.Trim();
        VariantId = variantId.Trim();
        Quantity = quantity;
        Status = InventoryReservationStatus.Reserved;
        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    /// <summary>
    /// Initializes a reservation including its product identifier.
    /// </summary>
    public InventoryReservation(string id, string franchiseId, string productId, string orderId, string variantId, int quantity, DateTime? expiresAtUtc = null)
        : this(id, franchiseId, orderId, variantId, quantity, expiresAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);
        ProductId = productId.Trim();
    }

    /// <summary>
    /// Restores a persisted inventory reservation.
    /// </summary>
    public static InventoryReservation Restore(string id, string franchiseId, string productId, string orderId, string variantId, int quantity, InventoryReservationStatus status, DateTime createdAtUtc, DateTime updatedAtUtc, DateTime? expiresAtUtc)
    {
        var reservation = new InventoryReservation(id, franchiseId, productId, orderId, variantId, quantity, expiresAtUtc);
        reservation.Status = status;
        reservation.CreatedAtUtc = createdAtUtc;
        reservation.UpdatedAtUtc = updatedAtUtc;
        return reservation;
    }

    /// <summary>
    /// Marks the reservation as committed.
    /// </summary>
    public void Commit()
    {
        EnsureReserved();
        Status = InventoryReservationStatus.Committed;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Releases the reservation.
    /// </summary>
    public void Release()
    {
        EnsureReserved();
        Status = InventoryReservationStatus.Released;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Marks committed inventory as restored after an eligible cancellation.</summary>
    public void MarkRestocked()
    {
        if (Status != InventoryReservationStatus.Committed)
            throw new InvalidOperationException("Only committed reservations can be marked restocked.");
        Status = InventoryReservationStatus.Restocked;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Marks an expired reservation as expired.
    /// </summary>
    public void Expire()
    {
        EnsureReserved();

        if (!ExpiresAtUtc.HasValue ||
            ExpiresAtUtc.Value > DateTime.UtcNow)
            throw new InvalidOperationException(
                "The reservation has not expired.");

        Status = InventoryReservationStatus.Expired;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    private void EnsureReserved()
    {
        if (Status != InventoryReservationStatus.Reserved)
            throw new InvalidOperationException(
                "Only active reservations can change status.");
    }
}
