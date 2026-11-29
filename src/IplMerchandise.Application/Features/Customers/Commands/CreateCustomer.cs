
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Features.Customers.Commands;

/// <summary>
/// Represents a request to create a customer profile.
/// </summary>
public sealed record CreateCustomerCommand(string IdentityUserId, string FullName, string? PhoneNumber);

/// <summary>
/// Handles customer profile creation.
/// </summary>
/// <remarks>
/// Initializes a new instance of the CreateCustomerCommandHandler.
/// </remarks>
public sealed class CreateCustomerCommandHandler(
    ICustomerRepository customerRepository)
{
    private readonly ICustomerRepository _customerRepository = customerRepository;

    /// <summary>
    /// Creates a customer profile and returns its identifier.
    /// </summary>
    public async Task<string> Handle(CreateCustomerCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.IdentityUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.FullName);

        if (await _customerRepository.ExistsByIdentityUserIdAsync(
                command.IdentityUserId,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "A customer profile already exists for this Identity user.");
        }

        var customer = new Customer(
            Guid.NewGuid().ToString(),
            command.IdentityUserId,
            command.FullName,
            command.PhoneNumber);

        await _customerRepository.AddAsync(
            customer,
            cancellationToken);

        return customer.Id;
    }
}
