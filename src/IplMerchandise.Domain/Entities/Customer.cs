
using IplMerchandise.Domain.ValueObjects;

namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents a customer and owns the customer's saved addresses.
/// </summary>
public sealed class Customer
{
    private readonly List<CustomerAddress> _addresses = [];

    /// <summary>
    /// Gets the customer identifier.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the linked ASP.NET Core Identity user identifier.
    /// </summary>
    public string IdentityUserId { get; private set; }

    /// <summary>
    /// Gets the customer's full name.
    /// </summary>
    public string FullName { get; private set; }

    /// <summary>
    /// Gets the customer's optional phone number.
    /// </summary>
    public string? PhoneNumber { get; private set; }

    /// <summary>
    /// Gets the date and time when the customer was created.
    /// </summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>
    /// Gets whether the customer account is active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Gets the customer's saved addresses.
    /// </summary>
    public IReadOnlyCollection<CustomerAddress> Addresses => _addresses.AsReadOnly();

    /// <summary>
    /// Initializes a new instance of the Customer class.
    /// </summary>
    public Customer(
        string id,
        string identityUserId,
        string fullName,
        string? phoneNumber = null,
        bool isActive = true,
        DateTime? createdAtUtc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);

        Id = id.Trim();
        IdentityUserId = identityUserId.Trim();
        FullName = fullName.Trim();
        PhoneNumber = NormalizePhoneNumber(phoneNumber);
        IsActive = isActive;
        CreatedAtUtc = createdAtUtc ?? DateTime.UtcNow;
    }

    /// <summary>
    /// Updates the customer's profile details.
    /// </summary>
    public void UpdateProfile(
        string fullName,
        string? phoneNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);

        FullName = fullName.Trim();
        PhoneNumber = NormalizePhoneNumber(phoneNumber);
    }

    /// <summary>
    /// Adds an address to the customer's address collection.
    /// </summary>
    public void AddAddress(CustomerAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (_addresses.Any(existing =>
                existing.Id.Equals(address.Id, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                $"An address with identifier '{address.Id}' already exists.");
        }

        if (_addresses.Count == 0)
        {
            address.SetDefault(true);
        }
        else if (address.IsDefault)
        {
            foreach (var existing in _addresses)
            {
                existing.SetDefault(false);
            }
        }

        _addresses.Add(address);
    }

    /// <summary>
    /// Updates an existing customer address.
    /// </summary>
    public void UpdateAddress(
        string addressId,
        string addressLine1,
        string? addressLine2,
        string city,
        string stateCode,
        string postalCode)
    {
        var address = GetAddress(addressId);

        address.UpdateDetails(
            addressLine1,
            addressLine2,
            city,
            stateCode,
            postalCode);
    }

    /// <summary>
    /// Sets the specified address as the customer's default address.
    /// </summary>
    public void SetDefaultAddress(string addressId)
    {
        var selectedAddress = GetAddress(addressId);

        foreach (var address in _addresses)
        {
            address.SetDefault(address.Id == selectedAddress.Id);
        }
    }

    /// <summary>
    /// Removes an address from the customer's address collection.
    /// </summary>
    public void RemoveAddress(string addressId)
    {
        var address = GetAddress(addressId);

        _addresses.Remove(address);

        if (address.IsDefault && _addresses.Count > 0)
        {
            _addresses[0].SetDefault(true);
        }
    }

    /// <summary>
    /// Activates the customer account.
    /// </summary>
    public void Activate()
    {
        IsActive = true;
    }

    /// <summary>
    /// Deactivates the customer account.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
    }

    private CustomerAddress GetAddress(string addressId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(addressId);

        return _addresses.FirstOrDefault(address =>
                   address.Id.Equals(
                       addressId.Trim(),
                       StringComparison.OrdinalIgnoreCase))
               ?? throw new InvalidOperationException(
                   $"Address '{addressId}' does not belong to this customer.");
    }

    private static string? NormalizePhoneNumber(string? phoneNumber)
    {
        return string.IsNullOrWhiteSpace(phoneNumber)
            ? null
            : IndianMobileNumber.Normalize(phoneNumber);
    }
}
