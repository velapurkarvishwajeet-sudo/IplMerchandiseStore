using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>Defines persistence operations for customer orders.</summary>
public interface IOrderRepository
{
    /// <summary>Adds a new order.</summary>
    Task AddAsync(Order order, IReadOnlyCollection<IplMerchandise.Domain.Entities.OrderStatusHistory> history, CancellationToken cancellationToken = default);

    /// <summary>Saves changes to an existing order and history.</summary>
    Task SaveAsync(Order order, IReadOnlyCollection<IplMerchandise.Domain.Entities.OrderStatusHistory> history, CancellationToken cancellationToken = default);

    /// <summary>Gets an order by identifier within a customer's partition.</summary>
    Task<Order?> GetByIdAsync(string customerId, string orderId, CancellationToken cancellationToken = default);

    /// <summary>Gets all orders for a customer, most recent first.</summary>
    Task<IReadOnlyList<Order>> GetByCustomerIdAsync(string customerId, CancellationToken cancellationToken = default);

    /// <summary>Gets a stable cursor-paged order history for a customer.</summary>
    Task<OrderListingPage> GetPageAsync(string customerId, int pageSize, string? continuationToken, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("Cursor-paged order history is not implemented by this repository.");
}
