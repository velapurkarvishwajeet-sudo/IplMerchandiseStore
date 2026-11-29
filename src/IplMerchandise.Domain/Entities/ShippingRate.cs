using IplMerchandise.Domain.ValueObjects;

namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents a flat shipping charge for an Indian state or union territory.
/// </summary>
public sealed class ShippingRate
{
    /// <summary>
    /// Gets the shipping rate identifier.
    /// </summary>
    public string Id { get; private set; }

    /// <summary>
    /// Gets the Indian state or union territory code.
    /// </summary>
    public string StateCode { get; private set; }

    /// <summary>
    /// Gets the optional state or union territory name.
    /// </summary>
    public string? StateName { get; private set; }

    /// <summary>
    /// Gets the flat shipping charge in INR.
    /// </summary>
    public decimal ShippingCharge { get; private set; }

    /// <summary>
    /// Gets whether this shipping rate is active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Gets the creation timestamp in UTC.
    /// </summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>
    /// Gets the last update timestamp in UTC.
    /// </summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>
    /// Initializes a shipping rate.
    /// </summary>
    public ShippingRate(string stateCode, decimal shippingCharge, string? stateName = null, bool isActive = true)
        : this(Guid.NewGuid().ToString(), stateCode, stateName, shippingCharge, isActive, DateTime.UtcNow, DateTime.UtcNow)
    {
    }

    private ShippingRate(string id, string stateCode, string? stateName, decimal shippingCharge, bool isActive, DateTime createdAtUtc, DateTime updatedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ValidateStateCode(stateCode);
        if (shippingCharge < 0 || decimal.Round(shippingCharge, 2) != shippingCharge)
            throw new ArgumentOutOfRangeException(nameof(shippingCharge), "Shipping charge must be nonnegative and have at most two decimal places.");
        if (createdAtUtc == default || updatedAtUtc < createdAtUtc)
            throw new ArgumentException("Valid UTC timestamps are required.");

        Id = id.Trim();
        StateCode = IndianStateCode.Normalize(stateCode);
        StateName = string.IsNullOrWhiteSpace(stateName) ? null : stateName.Trim();
        ShippingCharge = shippingCharge;
        IsActive = isActive;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>
    /// Restores a persisted shipping rate.
    /// </summary>
    public static ShippingRate Restore(string id, string stateCode, string? stateName, decimal shippingCharge, bool isActive, DateTime createdAtUtc, DateTime updatedAtUtc)
    {
        return new ShippingRate(id, stateCode, stateName, shippingCharge, isActive, createdAtUtc, updatedAtUtc);
    }

    /// <summary>
    /// Updates the shipping charge and optional state name.
    /// </summary>
    public void Update(decimal shippingCharge, string? stateName)
    {
        if (shippingCharge < 0 || decimal.Round(shippingCharge, 2) != shippingCharge)
            throw new ArgumentOutOfRangeException(nameof(shippingCharge));
        ShippingCharge = shippingCharge;
        StateName = string.IsNullOrWhiteSpace(stateName) ? null : stateName.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Activates the shipping rate.
    /// </summary>
    public void Activate()
    {
        IsActive = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Deactivates the shipping rate.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    private static void ValidateStateCode(string stateCode)
    {
        _ = IndianStateCode.Normalize(stateCode);
    }
}
