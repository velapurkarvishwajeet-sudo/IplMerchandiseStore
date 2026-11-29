namespace IplMerchandise.Api.Contracts.ShippingRates;

/// <summary>Represents a request to create or reactivate a shipping rate.</summary>
public sealed record CreateShippingRateRequest(string StateCode, decimal ShippingCharge, string? StateName);

/// <summary>Represents a request to update a shipping rate.</summary>
public sealed record UpdateShippingRateRequest(decimal ShippingCharge, string? StateName);

/// <summary>Represents a shipping rate response.</summary>
public sealed record ShippingRateResponse(string Id, string StateCode, string? StateName, decimal ShippingCharge, bool IsActive, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
