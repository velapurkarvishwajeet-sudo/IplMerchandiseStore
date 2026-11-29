namespace IplMerchandise.Domain.Enums;

/// <summary>
/// Defines reasons for a product or variant price change.
/// </summary>
public enum PriceChangeReason
{
    /// <summary>Price was changed by an administrator.</summary>
    AdministrativeUpdate = 1,

    /// <summary>Price was changed by a franchise or catalogue operation.</summary>
    CatalogueUpdate = 2
}
