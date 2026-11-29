using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Api.Contracts.Orders;

/// <summary>Represents a COD checkout request.</summary>
public sealed record CheckoutRequest(string AddressId, string? IdempotencyKey = null, decimal? AcceptedSubtotal = null);

/// <summary>Represents an order item response.</summary>
public sealed record OrderItemResponse(string Id, string FranchiseId, string ProductId, string ProductName, string VariantId, string SKU, string Size, int Quantity, decimal UnitPrice, decimal TotalPrice);

/// <summary>Represents an order shipping address response.</summary>
public sealed record OrderShippingAddressResponse(string RecipientName, string PhoneNumber, string AddressLine1, string? AddressLine2, string City, string StateCode, string PostalCode, string Country);

/// <summary>Represents an order status history response.</summary>
public sealed record OrderStatusHistoryResponse(string Id, OrderStatus? PreviousStatus, OrderStatus NewStatus, string? Remarks, DateTime ChangedAtUtc);

/// <summary>Represents an order response.</summary>
public sealed record OrderResponse(string Id, string OrderNumber, string CustomerId, IReadOnlyCollection<OrderItemResponse> Items, OrderShippingAddressResponse ShippingAddress, OrderStatus Status, PaymentMethod PaymentMethod, PaymentStatus PaymentStatus, decimal Subtotal, decimal ShippingCharge, decimal GrandTotal, int TotalQuantity, DateTime CreatedAtUtc, DateTime UpdatedAtUtc, IReadOnlyCollection<OrderStatusHistoryResponse> StatusHistory);
