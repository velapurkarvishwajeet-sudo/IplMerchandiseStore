
using IplMerchandise.Domain.ValueObjects;

namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents a customer's saved delivery address.
/// </summary>
public sealed class CustomerAddress
{
    /// <summary>
    /// Gets the address identifier.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the first address line.
    /// </summary>
    public string AddressLine1 { get; private set; }

    /// <summary>
    /// Gets the optional second address line.
    /// </summary>
    public string? AddressLine2 { get; private set; }

    /// <summary>
    /// Gets the city.
    /// </summary>
    public string City { get; private set; }

    /// <summary>
    /// Gets the state or union territory code.
    /// </summary>
    public string StateCode { get; private set; }

    /// <summary>
    /// Gets the Indian postal PIN code.
    /// </summary>
    public string PostalCode { get; private set; }

    /// <summary>
    /// Gets whether this is the customer's default address.
    /// </summary>
    public bool IsDefault { get; private set; }

    /// <summary>
    /// Initializes a new instance of the CustomerAddress class.
    /// </summary>
    public CustomerAddress(
        string id,
        string addressLine1,
        string? addressLine2,
        string city,
        string stateCode,
        string postalCode,
        bool isDefault = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(addressLine1);
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        ArgumentException.ThrowIfNullOrWhiteSpace(stateCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(postalCode);

        ValidatePostalCode(postalCode);

        Id = id.Trim();
        AddressLine1 = addressLine1.Trim();
        AddressLine2 = NormalizeOptional(addressLine2);
        City = city.Trim();
        StateCode = IndianStateCode.Normalize(stateCode);
        PostalCode = postalCode.Trim();
        IsDefault = isDefault;
    }

    /// <summary>
    /// Updates the address details.
    /// </summary>
    public void UpdateDetails(
        string addressLine1,
        string? addressLine2,
        string city,
        string stateCode,
        string postalCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(addressLine1);
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        ArgumentException.ThrowIfNullOrWhiteSpace(stateCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(postalCode);

        ValidatePostalCode(postalCode);

        AddressLine1 = addressLine1.Trim();
        AddressLine2 = NormalizeOptional(addressLine2);
        City = city.Trim();
        StateCode = IndianStateCode.Normalize(stateCode);
        PostalCode = postalCode.Trim();
    }

    /// <summary>
    /// Sets whether this address is the default address.
    /// </summary>
    public void SetDefault(bool isDefault)
    {
        IsDefault = isDefault;
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static void ValidatePostalCode(string postalCode)
    {
        var normalized = postalCode.Trim();

        if (normalized.Length != 6 ||
            !normalized.All(character => character is >= '0' and <= '9') ||
            normalized[0] == '0')
        {
            throw new ArgumentException(
                "A valid six-digit Indian postal PIN code is required.",
                nameof(postalCode));
        }
    }
}
