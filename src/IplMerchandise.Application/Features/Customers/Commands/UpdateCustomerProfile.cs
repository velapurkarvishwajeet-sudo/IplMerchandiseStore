
using IplMerchandise.Application.Abstractions.Persistence;

namespace IplMerchandise.Application.Features.Customers.Commands;

/// <summary>
/// Represents a request to update a customer's profile.
/// </summary>
public sealed record UpdateCustomerProfileCommand(string IdentityUserId, string FullName, string? PhoneNumber);

/// <summary>
/// Handles customer profile updates.
/// </summary>
public sealed class UpdateCustomerProfileCommandHandler
{
    private readonly ICustomerRepository _customerRepository;

    public UpdateCustomerProfileCommandHandler(
     ICustomerRepository customerRepository) => _customerRepository = customerRepository;

    /// <summary>
    /// Updates the profile belonging to the specified Identity user.
    /// </summary>
    public async Task Handle(UpdateCustomerProfileCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.IdentityUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.FullName);

        var customer = await _customerRepository.GetByIdentityUserIdAsync(
            command.IdentityUserId,
            cancellationToken) ?? throw new KeyNotFoundException("Customer profile was not found.");

        customer.UpdateProfile(
            command.FullName,
            command.PhoneNumber);

        await _customerRepository.SaveAsync(
            customer,
            cancellationToken);
    }
}
