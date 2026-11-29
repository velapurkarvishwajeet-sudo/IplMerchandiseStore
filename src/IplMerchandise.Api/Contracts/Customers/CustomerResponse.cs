
namespace IplMerchandise.Api.Contracts.Customers;

/// <summary>
/// Represents a customer profile response.
/// </summary>
public sealed record CustomerResponse(
    string Id,
    string FullName,
    string? PhoneNumber,
    bool IsActive,
    DateTime CreatedAtUtc,
    IReadOnlyList<CustomerAddressResponse> Addresses);

/// <summary>
/// Represents a customer address response.
/// </summary>
public sealed record CustomerAddressResponse(
    string Id,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string StateCode,
    string PostalCode,
    bool IsDefault);
