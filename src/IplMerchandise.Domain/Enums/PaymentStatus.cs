namespace IplMerchandise.Domain.Enums;

/// <summary>
/// Represents the COD collection status of an order.
/// </summary>
public enum PaymentStatus
{
    /// <summary>COD collection is pending.</summary>
    Pending = 1,

    /// <summary>COD collection was recorded.</summary>
    Paid = 2
}
