namespace IplMerchandise.Domain.Enums;

/// <summary>
/// Defines reasons for physical inventory quantity changes.
/// </summary>
public enum InventoryChangeReason
{
    InitialStock = 1,
    Purchase = 2,
    OrderCancellation = 3,
    ManualAdjustment = 4,
    DamagedStock = 5,
    StockReconciliation = 6,
    ReturnReceived = 7
}
