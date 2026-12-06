
using System.ComponentModel.DataAnnotations;
using IplMerchandise.Api.Contracts.Validation;

namespace IplMerchandise.Api.Contracts.Customers;

/// <summary>
/// Represents a request to update a customer profile.
/// </summary>
public sealed record UpdateCustomerProfileRequest
{
    /// <summary>Gets the customer's full name.</summary>
    [Required]
    [MaxLength(150)]
    public string FullName { get; init; } = string.Empty;

    /// <summary>Gets the customer's optional phone number.</summary>
    [IndianMobileNumber]
    [MaxLength(13)]
    public string? PhoneNumber { get; init; }
}

/// <summary>
/// Represents a request to add a customer address.
/// </summary>
public sealed record AddCustomerAddressRequest
{
    /// <summary>Gets the first address line.</summary>
    [Required]
    [MaxLength(150)]
    public string AddressLine1 { get; init; } = string.Empty;

    /// <summary>Gets the optional second address line.</summary>
    [MaxLength(150)]
    public string? AddressLine2 { get; init; }

    /// <summary>Gets the city.</summary>
    [Required]
    [MaxLength(100)]
    public string City { get; init; } = string.Empty;

    /// <summary>Gets the state code.</summary>
    [Required]
    [MaxLength(2)]
    [IndianStateCode]
    public string StateCode { get; init; } = string.Empty;

    /// <summary>Gets the six-digit Indian postal PIN code.</summary>
    [Required]
    [RegularExpression(@"^[1-9][0-9]{5}$")]
    public string PostalCode { get; init; } = string.Empty;

    /// <summary>Indicates whether this is the default address.</summary>
    public bool IsDefault { get; init; }
}

/// <summary>
/// Represents a request to update a customer address.
/// </summary>
public sealed record UpdateCustomerAddressRequest
{
    /// <summary>Gets the first address line.</summary>
    [Required]
    [MaxLength(150)]
    public string AddressLine1 { get; init; } = string.Empty;

    /// <summary>Gets the optional second address line.</summary>
    [MaxLength(150)]
    public string? AddressLine2 { get; init; }

    /// <summary>Gets the city.</summary>
    [Required]
    [MaxLength(100)]
    public string City { get; init; } = string.Empty;

    /// <summary>Gets the state code.</summary>
    [Required]
    [MaxLength(2)]
    [IndianStateCode]
    public string StateCode { get; init; } = string.Empty;

    /// <summary>Gets the six-digit Indian postal PIN code.</summary>
    [Required]
    [RegularExpression(@"^[1-9][0-9]{5}$")]
    public string PostalCode { get; init; } = string.Empty;
}
