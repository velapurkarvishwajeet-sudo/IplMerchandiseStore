using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Application.Features.Orders.Queries;

/// <summary>Requests all orders for an authenticated customer.</summary>
public sealed record GetCustomerOrdersQuery(string CustomerId);

/// <summary>Handles retrieval of a customer's orders.</summary>
public sealed class GetCustomerOrdersQueryHandler(IOrderRepository orderRepository)
{
    /// <summary>Gets the customer's orders.</summary>
    public async Task<IReadOnlyList<Order>> Handle(GetCustomerOrdersQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentException.ThrowIfNullOrWhiteSpace(query.CustomerId);
        return await orderRepository.GetByCustomerIdAsync(query.CustomerId, cancellationToken);
    }

    /// <summary>Gets one bounded, newest-first order-history page.</summary>
    public Task<OrderListingPage> HandlePage(string customerId, int pageSize, string? continuationToken, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        if (pageSize is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 100.");
        if (fromUtc.HasValue && fromUtc.Value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("fromUtc must be a UTC timestamp.", nameof(fromUtc));
        if (toUtc.HasValue && toUtc.Value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("toUtc must be a UTC timestamp.", nameof(toUtc));
        if (fromUtc.HasValue && toUtc.HasValue && fromUtc > toUtc)
            throw new ArgumentException("fromUtc cannot be later than toUtc.");
        return orderRepository.GetPageAsync(customerId, pageSize, continuationToken, fromUtc, toUtc, cancellationToken);
    }
}

/// <summary>Requests a customer order by identifier.</summary>
public sealed record GetOrderByIdQuery(string CustomerId, string OrderId);

/// <summary>Handles authenticated customer order lookup.</summary>
public sealed class GetOrderByIdQueryHandler(IOrderRepository orderRepository)
{
    /// <summary>Gets an order only when it belongs to the customer.</summary>
    public async Task<Order?> Handle(GetOrderByIdQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentException.ThrowIfNullOrWhiteSpace(query.CustomerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(query.OrderId);
        var order = await orderRepository.GetByIdAsync(query.CustomerId, query.OrderId, cancellationToken);
        return order?.CustomerId == query.CustomerId ? order : null;
    }
}

/// <summary>Requests a filtered order page for the Admin console.</summary>
public sealed record GetAdminOrdersQuery(
    int PageSize,
    string? ContinuationToken,
    OrderStatus? Status,
    string? Search,
    string? CustomerFilter = null,
    string SortDirection = "desc");

/// <summary>Handles administrative order listing.</summary>
public sealed class GetAdminOrdersQueryHandler(IOrderRepository orderRepository)
{
    /// <summary>Gets one bounded, newest-first order page.</summary>
    public Task<OrderListingPage> Handle(
        GetAdminOrdersQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.PageSize is < 1 or > 50)
            throw new ArgumentOutOfRangeException(nameof(query.PageSize), "Page size must be between 1 and 50.");
        if (query.ContinuationToken?.Length > 8192)
            throw new ArgumentException("The continuation token exceeds the supported length.", nameof(query.ContinuationToken));
        if (query.Search?.Length > 100)
            throw new ArgumentException("Search cannot exceed 100 characters.", nameof(query.Search));
        if (query.CustomerFilter?.Length > 100)
            throw new ArgumentException("Customer filter cannot exceed 100 characters.", nameof(query.CustomerFilter));
        if (query.Status.HasValue && !Enum.IsDefined(query.Status.Value))
            throw new ArgumentOutOfRangeException(nameof(query.Status));
        var sortAscending = string.Equals(query.SortDirection, "asc", StringComparison.OrdinalIgnoreCase);
        if (!sortAscending && !string.Equals(query.SortDirection, "desc", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Sort direction must be 'asc' or 'desc'.", nameof(query.SortDirection));

        return orderRepository.GetAdminPageAsync(
            query.PageSize,
            query.ContinuationToken,
            query.Status,
            query.Search,
            query.CustomerFilter,
            sortAscending,
            cancellationToken);
    }
}
