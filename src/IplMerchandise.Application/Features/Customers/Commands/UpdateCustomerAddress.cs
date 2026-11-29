
using IplMerchandise.Application.Abstractions.Persistence;

namespace IplMerchandise.Application.Features.Customers.Commands;

/// <summary>
/// Represents a request to update a saved customer address.
/// </summary>
public sealed record UpdateCustomerAddressCommand(string IdentityUserId, string AddressId, string AddressLine1,
    string? AddressLine2, string City, string StateCode, string PostalCode);

/// <summary>
/// Handles customer address updates.
/// </summary>
/// <remarks>
/// Initializes a new instance of the UpdateCustomerAddressCommandHandler.
/// </remarks>
public sealed class UpdateCustomerAddressCommandHandler(
    ICustomerRepository customerRepository)
{
    private readonly ICustomerRepository _customerRepository = customerRepository;

    /// <summary>
    /// Updates an address belonging to the specified customer.
    /// </summary>
    public async Task Handle(UpdateCustomerAddressCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.IdentityUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.AddressId);

        var customer = await _customerRepository.GetByIdentityUserIdAsync(
            command.IdentityUserId,
            cancellationToken) ?? throw new KeyNotFoundException("Customer profile was not found.");

        customer.UpdateAddress(
            command.AddressId,
            command.AddressLine1,
            command.AddressLine2,
            command.City,
            command.StateCode,
            command.PostalCode);

        await _customerRepository.SaveAsync(
            customer,
            cancellationToken);
    }
}
