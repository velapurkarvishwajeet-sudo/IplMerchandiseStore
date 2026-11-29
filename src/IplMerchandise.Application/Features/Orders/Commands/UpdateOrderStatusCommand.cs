using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Application.Features.Orders.Commands;

/// <summary>Requests an administrative order status transition.</summary>
public sealed record UpdateOrderStatusCommand(string CustomerId, string OrderId, OrderStatus NewStatus);

/// <summary>Handles administrative order lifecycle transitions.</summary>
public sealed class UpdateOrderStatusCommandHandler(
    IOrderRepository orderRepository,
    IInventoryReservationRepository reservationRepository)
{
    /// <summary>Applies a lifecycle transition and persists status history.</summary>
    public async Task Handle(UpdateOrderStatusCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.CustomerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.OrderId);
        var order = await orderRepository.GetByIdAsync(command.CustomerId, command.OrderId, cancellationToken)
            ?? throw new KeyNotFoundException("Order was not found.");

        var isShipmentStatus = command.NewStatus is OrderStatus.Shipped or OrderStatus.Delivered;
        var alreadyAtRequestedShipmentStatus =
            isShipmentStatus && order.Status == command.NewStatus;

        if (!alreadyAtRequestedShipmentStatus)
        {
            switch (command.NewStatus)
            {
                case OrderStatus.Confirmed: order.Confirm(); break;
                case OrderStatus.Processing: order.StartProcessing(); break;
                case OrderStatus.Packed: order.MarkAsPacked(); break;
                case OrderStatus.Shipped: order.Ship(); break;
                case OrderStatus.Delivered: order.Deliver(); break;
                default: throw new InvalidOperationException("The requested status is not an administrative fulfilment transition.");
            }
        }

        if (isShipmentStatus)
        {
            var reservations = await reservationRepository.GetByOrderIdAsync(order.Id, cancellationToken);
            foreach (var reservation in reservations.Where(
                         item => item.Status is InventoryReservationStatus.Reserved or InventoryReservationStatus.Committed))
            {
                await reservationRepository.CommitAsync(reservation, cancellationToken);
            }
        }

        if (!alreadyAtRequestedShipmentStatus)
            await orderRepository.SaveAsync(order, order.StatusHistory, cancellationToken);
    }
}

/// <summary>Requests cancellation of an eligible customer order.</summary>
public sealed record CancelOrderCommand(string CustomerId, string OrderId);

/// <summary>Handles owned order cancellation and reservation release.</summary>
public sealed class CancelOrderCommandHandler(IOrderRepository orderRepository, IInventoryReservationRepository reservationRepository)
{
    /// <summary>Cancels an order and releases all active reservations.</summary>
    public async Task Handle(CancelOrderCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.CustomerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.OrderId);

        var order = await orderRepository.GetByIdAsync(command.CustomerId, command.OrderId, cancellationToken)
            ?? throw new KeyNotFoundException("Order was not found.");
        if (order.Status != OrderStatus.Cancelled)
            order.Cancel();

        var reservations = await reservationRepository.GetByOrderIdAsync(order.Id, cancellationToken);
        foreach (var reservation in reservations)
        {
            if (reservation.Status == IplMerchandise.Domain.Enums.InventoryReservationStatus.Reserved)
                await reservationRepository.ReleaseAsync(reservation, cancellationToken);
            else if (reservation.Status == IplMerchandise.Domain.Enums.InventoryReservationStatus.Committed)
                await reservationRepository.RestoreCommittedAsync(reservation, cancellationToken);
        }

        await orderRepository.SaveAsync(order, order.StatusHistory, cancellationToken);
    }
}
