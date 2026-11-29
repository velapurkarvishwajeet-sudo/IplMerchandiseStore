
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents a customer's merchandise order.
/// </summary>
public sealed class Order
{
    private readonly List<OrderItem> _items = [];
    private readonly List<OrderStatusHistory> _statusHistory = [];

    /// <summary>
    /// Gets the order identifier.
    /// </summary>
    public string Id { get; private set; }

    /// <summary>
    /// Gets the customer identifier.
    /// </summary>
    public string CustomerId { get; private set; }

    /// <summary>
    /// Gets the unique order number.
    /// </summary>
    public string OrderNumber { get; private set; }

    /// <summary>
    /// Gets the order items.
    /// </summary>
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    /// <summary>
    /// Gets the immutable order status history.
    /// </summary>
    public IReadOnlyCollection<OrderStatusHistory> StatusHistory => _statusHistory.AsReadOnly();

    /// <summary>
    /// Gets the shipping address snapshot.
    /// </summary>
    public OrderShippingAddress ShippingAddress { get; private set; }

    /// <summary>
    /// Gets the order lifecycle status.
    /// </summary>
    public OrderStatus Status { get; private set; }

    /// <summary>
    /// Gets the payment method.
    /// </summary>
    public PaymentMethod PaymentMethod { get; private set; }

    /// <summary>
    /// Gets the payment collection status.
    /// </summary>
    public PaymentStatus PaymentStatus { get; private set; }

    /// <summary>
    /// Gets the subtotal of all order items.
    /// </summary>
    public decimal Subtotal => _items.Sum(item => item.TotalPrice);

    /// <summary>
    /// Gets the shipping charge.
    /// </summary>
    public decimal ShippingCharge { get; private set; }

    /// <summary>
    /// Gets the final order amount.
    /// </summary>
    public decimal GrandTotal => Subtotal + ShippingCharge;

    /// <summary>
    /// Gets the total number of ordered units.
    /// </summary>
    public int TotalQuantity => _items.Sum(item => item.Quantity);

    /// <summary>
    /// Gets the order creation timestamp in UTC.
    /// </summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>
    /// Gets the last order update timestamp in UTC.
    /// </summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>
    /// Initializes a new customer order.
    /// </summary>
    public Order(
        string customerId,
        string orderNumber,
        IEnumerable<OrderItem> items,
        OrderShippingAddress shippingAddress,
        decimal shippingCharge)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(orderNumber);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(shippingAddress);

        if (shippingCharge < 0)
            throw new ArgumentOutOfRangeException(
                nameof(shippingCharge),
                "Shipping charge cannot be negative.");

        var orderItems = items.ToList();

        ValidateItems(orderItems);

        Id = Guid.NewGuid().ToString();
        CustomerId = customerId.Trim();
        OrderNumber = orderNumber.Trim();
        ShippingAddress = shippingAddress;
        ShippingCharge = shippingCharge;

        _items.AddRange(orderItems);
        _statusHistory.Add(new OrderStatusHistory(Id, null, OrderStatus.Pending, "Order checkout initiated."));

        Status = OrderStatus.Pending;
        PaymentMethod = PaymentMethod.CashOnDelivery;
        PaymentStatus = PaymentStatus.Pending;

        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    private Order(
        string id,
        string customerId,
        string orderNumber,
        IEnumerable<OrderItem> items,
        OrderShippingAddress shippingAddress,
        OrderStatus status,
        PaymentMethod paymentMethod,
        PaymentStatus paymentStatus,
        decimal shippingCharge,
        DateTime createdAtUtc,
        DateTime updatedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(orderNumber);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(shippingAddress);

        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status));

        if (!Enum.IsDefined(paymentMethod))
            throw new ArgumentOutOfRangeException(nameof(paymentMethod));

        if (!Enum.IsDefined(paymentStatus))
            throw new ArgumentOutOfRangeException(nameof(paymentStatus));

        if (shippingCharge < 0)
            throw new ArgumentOutOfRangeException(nameof(shippingCharge));

        var orderItems = items.ToList();

        ValidateItems(orderItems);

        if (createdAtUtc == default)
            throw new ArgumentException("Creation timestamp is required.", nameof(createdAtUtc));

        if (updatedAtUtc < createdAtUtc)
            throw new ArgumentException(
                "Update timestamp cannot be earlier than creation timestamp.",
                nameof(updatedAtUtc));

        Id = id.Trim();
        CustomerId = customerId.Trim();
        OrderNumber = orderNumber.Trim();
        ShippingAddress = shippingAddress;
        ShippingCharge = shippingCharge;
        Status = status;
        PaymentMethod = paymentMethod;
        PaymentStatus = paymentStatus;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;

        _items.AddRange(orderItems);
    }

    /// <summary>
    /// Restores an order using its persisted state.
    /// </summary>
    public static Order Restore(
        string id,
        string customerId,
        string orderNumber,
        IEnumerable<OrderItem> items,
        OrderShippingAddress shippingAddress,
        OrderStatus status,
        PaymentMethod paymentMethod,
        PaymentStatus paymentStatus,
        decimal shippingCharge,
        DateTime createdAtUtc,
        DateTime updatedAtUtc)
    {
        return new Order(
            id,
            customerId,
            orderNumber,
            items,
            shippingAddress,
            status,
            paymentMethod,
            paymentStatus,
            shippingCharge,
            createdAtUtc,
            updatedAtUtc);
    }

    /// <summary>
    /// Confirms a pending order.
    /// </summary>
    public void Confirm()
    {
        EnsureStatus(OrderStatus.Pending);

        var previousStatus = Status;
        Status = OrderStatus.Confirmed;
        AddHistory(previousStatus, Status, "Order inventory reservations completed.");
        UpdateTimestamp();
    }

    /// <summary>
    /// Starts processing a confirmed order.
    /// </summary>
    public void StartProcessing()
    {
        EnsureStatus(OrderStatus.Confirmed);

        var previousStatus = Status;
        Status = OrderStatus.Processing;
        AddHistory(previousStatus, Status);
        UpdateTimestamp();
    }

    /// <summary>
    /// Marks an order as packed.
    /// </summary>
    public void MarkAsPacked()
    {
        EnsureStatus(OrderStatus.Processing);

        var previousStatus = Status;
        Status = OrderStatus.Packed;
        AddHistory(previousStatus, Status);
        UpdateTimestamp();
    }

    /// <summary>
    /// Marks an order as shipped.
    /// </summary>
    public void Ship()
    {
        EnsureStatus(OrderStatus.Packed);

        var previousStatus = Status;
        Status = OrderStatus.Shipped;
        AddHistory(previousStatus, Status);
        UpdateTimestamp();
    }

    /// <summary>
    /// Marks an order as delivered.
    /// </summary>
    public void Deliver()
    {
        EnsureStatus(OrderStatus.Shipped);

        var previousStatus = Status;
        Status = OrderStatus.Delivered;
        AddHistory(previousStatus, Status);
        UpdateTimestamp();
    }

    /// <summary>
    /// Records successful cash-on-delivery payment collection.
    /// </summary>
    public void MarkPaymentAsPaid()
    {
        if (Status != OrderStatus.Delivered)
            throw new InvalidOperationException(
                "Payment can only be collected for a delivered order.");

        if (PaymentStatus != PaymentStatus.Pending)
            throw new InvalidOperationException(
                $"Payment cannot be marked as paid when its current status is '{PaymentStatus}'.");

        PaymentStatus = PaymentStatus.Paid;
        UpdateTimestamp();
    }

    /// <summary>
    /// Cancels an order before it is shipped.
    /// </summary>
    public void Cancel()
    {
        if (Status is OrderStatus.Shipped
            or OrderStatus.Delivered
            or OrderStatus.Cancelled)
        {
            throw new InvalidOperationException(
                $"An order with status '{Status}' cannot be cancelled.");
        }

        if (PaymentStatus == PaymentStatus.Paid)
        {
            throw new InvalidOperationException(
                "A paid order cannot be cancelled through this operation.");
        }

        var previousStatus = Status;
        Status = OrderStatus.Cancelled;
        AddHistory(previousStatus, Status);
        UpdateTimestamp();
    }

    private static void ValidateItems(IReadOnlyCollection<OrderItem> items)
    {
        if (items.Count == 0)
            throw new ArgumentException("An order must contain at least one item.", nameof(items));

        if (items.Any(item => item is null))
            throw new ArgumentException("Order items cannot contain null values.", nameof(items));
    }

    private void EnsureStatus(OrderStatus expectedStatus)
    {
        if (Status != expectedStatus)
        {
            throw new InvalidOperationException(
                $"Order status must be '{expectedStatus}' to perform this operation. Current status: '{Status}'.");
        }
    }

    /// <summary>
    /// Restores status history from persisted records.
    /// </summary>
    public void RestoreStatusHistory(IEnumerable<OrderStatusHistory> history)
    {
        ArgumentNullException.ThrowIfNull(history);
        _statusHistory.Clear();
        _statusHistory.AddRange(history);
    }

    private void AddHistory(OrderStatus previousStatus, OrderStatus newStatus, string? remarks = null)
    {
        _statusHistory.Add(new OrderStatusHistory(Id, previousStatus, newStatus, remarks));
    }

    private void UpdateTimestamp()
    {
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
