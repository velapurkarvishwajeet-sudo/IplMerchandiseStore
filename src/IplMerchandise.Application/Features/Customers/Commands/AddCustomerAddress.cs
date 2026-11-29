
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Features.Customers.Commands;

/// <summary>
/// Represents a request to add a customer address.
/// </summary>
public sealed record AddCustomerAddressCommand(string IdentityUserId, string AddressLine1, string? AddressLine2,
    string City, string StateCode, string PostalCode, bool IsDefault = false);

/// <summary>
/// Handles customer address creation.
/// </summary>
/// <remarks>
/// Initializes a new instance of the AddCustomerAddressCommandHandler.
/// </remarks>
public sealed class AddCustomerAddressCommandHandler(
    ICustomerRepository customerRepository)
{
    private readonly ICustomerRepository _customerRepository = customerRepository;

    /// <summary>
    /// Adds an address and returns its identifier.
    /// </summary>
    public async Task<string> Handle(AddCustomerAddressCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.IdentityUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.AddressLine1);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.City);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.StateCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.PostalCode);

        var customer = await _customerRepository.GetByIdentityUserIdAsync(
            command.IdentityUserId,
            cancellationToken);

        if (customer is null)
        {
            throw new KeyNotFoundException("Customer profile was not found.");
        }

        if (!customer.IsActive)
        {
            throw new InvalidOperationException(
                "An inactive customer cannot add an address.");
        }

        var address = new CustomerAddress(
            Guid.NewGuid().ToString(),
            command.AddressLine1,
            command.AddressLine2,
            command.City,
            command.StateCode,
            command.PostalCode,
            command.IsDefault);

        customer.AddAddress(address);

        await _customerRepository.SaveAsync(
            customer,
            cancellationToken);

        return address.Id;
    }
}
