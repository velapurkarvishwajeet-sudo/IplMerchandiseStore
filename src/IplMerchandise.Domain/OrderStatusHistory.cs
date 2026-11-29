using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents an immutable record of an order status transition.
/// </summary>
public sealed class OrderStatusHistory
{
    /// <summary>
    /// Gets the status history identifier.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the associated order identifier.
    /// </summary>
    public string OrderId { get; }

    /// <summary>
    /// Gets the previous order status.
    /// </summary>
    public OrderStatus? PreviousStatus { get; }

    /// <summary>
    /// Gets the new order status.
    /// </summary>
    public OrderStatus NewStatus { get; }

    /// <summary>
    /// Gets the optional transition remarks.
    /// </summary>
    public string? Remarks { get; }

    /// <summary>
    /// Gets the transition timestamp in UTC.
    /// </summary>
    public DateTime ChangedAtUtc { get; }

    /// <summary>
    /// Initializes a new order status history entry.
    /// </summary>
    public OrderStatusHistory(
        string orderId,
        OrderStatus? previousStatus,
        OrderStatus newStatus,
        string? remarks = null)
        : this(
            Guid.NewGuid().ToString(),
            orderId,
            previousStatus,
            newStatus,
            remarks,
            DateTime.UtcNow)
    {
    }

    private OrderStatusHistory(
        string id,
        string orderId,
        OrderStatus? previousStatus,
        OrderStatus newStatus,
        string? remarks,
        DateTime changedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(orderId);

        if (previousStatus.HasValue && !Enum.IsDefined(previousStatus.Value))
            throw new ArgumentOutOfRangeException(nameof(previousStatus));

        if (!Enum.IsDefined(newStatus))
            throw new ArgumentOutOfRangeException(nameof(newStatus));

        if (changedAtUtc == default)
            throw new ArgumentException(
                "A valid UTC timestamp is required.",
                nameof(changedAtUtc));

        Id = id.Trim();
        OrderId = orderId.Trim();
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        Remarks = string.IsNullOrWhiteSpace(remarks)
            ? null
            : remarks.Trim();
        ChangedAtUtc = changedAtUtc;
    }

    /// <summary>
    /// Restores a persisted order status history entry.
    /// </summary>
    public static OrderStatusHistory Restore(
        string id,
        string orderId,
        OrderStatus? previousStatus,
        OrderStatus newStatus,
        string? remarks,
        DateTime changedAtUtc)
    {
        return new OrderStatusHistory(
            id,
            orderId,
            previousStatus,
            newStatus,
            remarks,
            changedAtUtc);
    }
}
