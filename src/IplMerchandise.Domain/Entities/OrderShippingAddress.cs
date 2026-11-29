
using IplMerchandise.Domain.ValueObjects;

namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents an immutable shipping address snapshot captured when an order is placed.
/// </summary>
public sealed class OrderShippingAddress
{
    /// <summary>
    /// Gets the recipient's full name.
    /// </summary>
    public string RecipientName { get; }

    /// <summary>
    /// Gets the recipient's phone number.
    /// </summary>
    public string PhoneNumber { get; }

    /// <summary>
    /// Gets the first address line.
    /// </summary>
    public string AddressLine1 { get; }

    /// <summary>
    /// Gets the optional second address line.
    /// </summary>
    public string? AddressLine2 { get; }

    /// <summary>
    /// Gets the delivery city.
    /// </summary>
    public string City { get; }

    /// <summary>
    /// Gets the state or union territory code.
    /// </summary>
    public string StateCode { get; }

    /// <summary>
    /// Gets the Indian postal PIN code.
    /// </summary>
    public string PostalCode { get; }

    /// <summary>
    /// Gets the destination country.
    /// </summary>
    public string Country { get; }

    /// <summary>
    /// Initializes an immutable shipping address snapshot.
    /// </summary>
    public OrderShippingAddress(
        string recipientName,
        string phoneNumber,
        string addressLine1,
        string? addressLine2,
        string city,
        string stateCode,
        string postalCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipientName);
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(addressLine1);
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        ArgumentException.ThrowIfNullOrWhiteSpace(stateCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(postalCode);

        var normalizedPhoneNumber = IndianMobileNumber.Normalize(phoneNumber);
        var normalizedPostalCode = postalCode.Trim();

        ValidatePostalCode(normalizedPostalCode);

        RecipientName = recipientName.Trim();
        PhoneNumber = normalizedPhoneNumber;
        AddressLine1 = addressLine1.Trim();
        AddressLine2 = string.IsNullOrWhiteSpace(addressLine2)
            ? null
            : addressLine2.Trim();
        City = city.Trim();
        StateCode = IndianStateCode.Normalize(stateCode);
        PostalCode = normalizedPostalCode;
        Country = "India";
    }

    private static void ValidatePostalCode(string postalCode)
    {
        if (postalCode.Length != 6 ||
            !postalCode.All(character => character is >= '0' and <= '9') ||
            postalCode[0] == '0')
        {
            throw new ArgumentException(
                "A valid six-digit Indian postal PIN code is required.",
                nameof(postalCode));
        }
    }
}
