
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>
/// Defines persistence operations for customer profiles.
/// </summary>
public interface ICustomerRepository
{
    /// <summary>
    /// Checks whether a customer exists for the specified Identity user.
    /// </summary>
    Task<bool> ExistsByIdentityUserIdAsync(
        string identityUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new customer profile.
    /// </summary>
    Task AddAsync(
        Customer customer,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a customer by its identifier.
    /// </summary>
    Task<Customer?> GetByIdAsync(
        string customerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a customer by its Identity user identifier.
    /// </summary>
    Task<Customer?> GetByIdentityUserIdAsync(
        string identityUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves changes to an existing customer profile.
    /// </summary>
    Task SaveAsync(
        Customer customer,
        CancellationToken cancellationToken = default);
}
