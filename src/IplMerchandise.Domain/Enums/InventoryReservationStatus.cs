namespace IplMerchandise.Domain.Enums;

/// <summary>
/// Defines the lifecycle states of an inventory reservation.
/// </summary>
public enum InventoryReservationStatus
{
    Reserved = 1,
    Committed = 2,
    Released = 3,
    Expired = 4,
    Restocked = 5
}
