using System.ComponentModel.DataAnnotations;
using IplMerchandise.Domain.Enums;
using IplMerchandise.Domain.ValueObjects;

namespace IplMerchandise.Api.Contracts.Validation;

/// <summary>Validates optional Indian mobile-number input.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class IndianMobileNumberAttribute : ValidationAttribute
{
    /// <inheritdoc />
    public override bool IsValid(object? value) =>
        value is null || value is string phone &&
        (string.IsNullOrWhiteSpace(phone) || IndianMobileNumber.TryNormalize(phone) is not null);
}

/// <summary>Validates a product type supported by the catalogue.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class AllowedMerchandiseProductTypeAttribute : ValidationAttribute
{
    public AllowedMerchandiseProductTypeAttribute() =>
        ErrorMessage = $"Product type must be one of: {string.Join(", ", MerchandiseProductTypes.Allowed)}.";

    public override bool IsValid(object? value) => MerchandiseProductTypes.IsAllowed(value as string);
}

/// <summary>Validates an Indian state or union-territory code.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class IndianStateCodeAttribute : ValidationAttribute
{
    /// <inheritdoc />
    public override bool IsValid(object? value) =>
        value is string stateCode && IndianStateCode.TryNormalize(stateCode) is not null;
}

/// <summary>Validates a positive decimal amount with at most two fractional digits.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class PositiveCurrencyAmountAttribute : ValidationAttribute
{
    /// <inheritdoc />
    public override bool IsValid(object? value) =>
        value is decimal amount && amount > 0 && decimal.Round(amount, 2) == amount;
}
