using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>Defines persistence operations for inventory reservations.</summary>
public interface IInventoryReservationRepository
{
    /// <summary>Durably reserves stock and records the reservation.</summary>
    Task<InventoryReservation?> ReserveAsync(string franchiseId, string productId, string orderId, string variantId, int quantity, CancellationToken cancellationToken = default);

    /// <summary>Releases a reservation and restores sellable stock.</summary>
    Task ReleaseAsync(InventoryReservation reservation, CancellationToken cancellationToken = default);

    /// <summary>Commits a reservation and consumes physical stock.</summary>
    Task CommitAsync(InventoryReservation reservation, CancellationToken cancellationToken = default);

    /// <summary>Restores committed on-hand stock once for an eligible cancellation.</summary>
    Task RestoreCommittedAsync(InventoryReservation reservation, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("Committed inventory restoration is not implemented by this repository.");

    /// <summary>Gets a reservation by identifier.</summary>
    Task<InventoryReservation?> GetByIdAsync(string franchiseId, string reservationId, CancellationToken cancellationToken = default);

    /// <summary>Gets all reservations associated with an order.</summary>
    Task<IReadOnlyList<InventoryReservation>> GetByOrderIdAsync(string orderId, CancellationToken cancellationToken = default);
}
