using System.ComponentModel.DataAnnotations;
using IplMerchandise.Api.Contracts.Validation;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Api.Contracts.Products;

/// <summary>Request to change a product's INR unit price.</summary>
public sealed record UpdateProductPriceRequest
{
    /// <summary>Gets the new product price.</summary>
    [Range(typeof(decimal), "0.01", "999999999")]
    [PositiveCurrencyAmount]
    public decimal Price { get; init; }

    /// <summary>Gets the administrative reason recorded in the immutable audit.</summary>
    [EnumDataType(typeof(PriceChangeReason))]
    public PriceChangeReason ChangeReason { get; init; } = PriceChangeReason.AdministrativeUpdate;
}
