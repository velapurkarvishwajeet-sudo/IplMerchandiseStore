using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>
/// Defines persistence operations for customer carts.
/// </summary>
public interface ICartRepository
{
    /// <summary>
    /// Retrieves a cart belonging to the specified customer.
    /// </summary>
    Task<Cart?> GetByCustomerIdAsync(
        string customerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new cart.
    /// </summary>
    Task AddAsync(
        Cart cart,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves changes to an existing cart.
    /// </summary>
    Task SaveAsync(
        Cart cart,
        CancellationToken cancellationToken = default);
}
