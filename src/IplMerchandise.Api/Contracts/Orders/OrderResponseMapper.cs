using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Api.Contracts.Orders;

internal static class OrderResponseMapper
{
    public static OrderResponse Map(Order order) => new(
        order.Id,
        order.OrderNumber,
        order.CustomerId,
        [.. order.Items.Select(item => new OrderItemResponse(
            item.Id,
            item.FranchiseId,
            item.ProductId,
            item.ProductName,
            item.VariantId,
            item.SKU,
            item.Size,
            item.Quantity,
            item.UnitPrice,
            item.TotalPrice))],
        new OrderShippingAddressResponse(
            order.ShippingAddress.RecipientName,
            order.ShippingAddress.PhoneNumber,
            order.ShippingAddress.AddressLine1,
            order.ShippingAddress.AddressLine2,
            order.ShippingAddress.City,
            order.ShippingAddress.StateCode,
            order.ShippingAddress.PostalCode,
            order.ShippingAddress.Country),
        order.Status,
        order.PaymentMethod,
        order.PaymentStatus,
        order.Subtotal,
        order.ShippingCharge,
        order.GrandTotal,
        order.TotalQuantity,
        order.CreatedAtUtc,
        order.UpdatedAtUtc,
        [.. order.StatusHistory
            .OrderBy(item => item.ChangedAtUtc)
            .Select(item => new OrderStatusHistoryResponse(
                item.Id,
                item.PreviousStatus,
                item.NewStatus,
                item.Remarks,
                item.ChangedAtUtc))]);
}
