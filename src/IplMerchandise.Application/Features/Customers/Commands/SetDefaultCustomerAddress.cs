
using IplMerchandise.Application.Abstractions.Persistence;

namespace IplMerchandise.Application.Features.Customers.Commands.SetDefaultCustomerAddress;

/// <summary>
/// Represents a request to change the customer's default address.
/// </summary>
public sealed record SetDefaultCustomerAddressCommand(string IdentityUserId, string AddressId);

/// <summary>
/// Handles changes to the customer's default address.
/// </summary>
public sealed class SetDefaultCustomerAddressCommandHandler(
    ICustomerRepository customerRepository)
{
    private readonly ICustomerRepository _customerRepository = customerRepository;

    /// <summary>
    /// Sets the specified address as the customer's default address.
    /// </summary>
    public async Task Handle(SetDefaultCustomerAddressCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.IdentityUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.AddressId);

        var customer = await _customerRepository.GetByIdentityUserIdAsync(
            command.IdentityUserId,
            cancellationToken) ?? throw new KeyNotFoundException("Customer profile was not found.");

        customer.SetDefaultAddress(command.AddressId);

        await _customerRepository.SaveAsync(
            customer,
            cancellationToken);
    }
}
