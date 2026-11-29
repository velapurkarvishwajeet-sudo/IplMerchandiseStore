
using IplMerchandise.Application.Abstractions.Persistence;

namespace IplMerchandise.Application.Features.Customers.Commands;

/// <summary>
/// Represents a request to remove a saved customer address.
/// </summary>
public sealed record RemoveCustomerAddressCommand(string IdentityUserId, string AddressId);

/// <summary>
/// Handles customer address removal.
/// </summary>
/// <remarks>
/// Initializes a new instance of the RemoveCustomerAddressCommandHandler.
/// </remarks>
public sealed class RemoveCustomerAddressCommandHandler(
    ICustomerRepository customerRepository)
{
    private readonly ICustomerRepository _customerRepository = customerRepository;

    /// <summary>
    /// Removes an address belonging to the specified customer.
    /// </summary>
    public async Task Handle(RemoveCustomerAddressCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.IdentityUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.AddressId);

        var customer = await _customerRepository.GetByIdentityUserIdAsync(
            command.IdentityUserId,
            cancellationToken) ?? throw new KeyNotFoundException("Customer profile was not found.");

        customer.RemoveAddress(command.AddressId);

        await _customerRepository.SaveAsync(
            customer,
            cancellationToken);
    }
}
