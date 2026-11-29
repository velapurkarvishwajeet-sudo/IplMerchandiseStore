using IplMerchandise.Application.Features.Orders.Queries;
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Application.Tests.Features.Orders;

public sealed class GetCustomerOrdersQueryTests
{
    [Fact]
    public async Task HandlePage_ShouldRejectFromUtcLaterThanToUtc()
    {
        var handler = new GetCustomerOrdersQueryHandler(null!);
        var fromUtc = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        var toUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.HandlePage("customer-1", 20, null, fromUtc, toUtc));
    }

    [Fact]
    public async Task AdminHandler_ShouldForwardListingFilters()
    {
        var repository = new FakeOrderRepository();
        var handler = new GetAdminOrdersQueryHandler(repository);

        await handler.Handle(new GetAdminOrdersQuery(25, "cursor", OrderStatus.Shipped, "ord-1", "Alex", "asc"));

        Assert.Equal(25, repository.PageSize);
        Assert.Equal("cursor", repository.ContinuationToken);
        Assert.Equal(OrderStatus.Shipped, repository.Status);
        Assert.Equal("ord-1", repository.Search);
        Assert.Equal("Alex", repository.CustomerFilter);
        Assert.True(repository.SortAscending);
    }

    [Fact]
    public async Task AdminHandler_ShouldRejectUnsupportedSortDirection()
    {
        var handler = new GetAdminOrdersQueryHandler(null!);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.Handle(new GetAdminOrdersQuery(20, null, null, null, null, "sideways")));
    }

    [Fact]
    public async Task AdminHandler_ShouldRejectPageSizeAboveFifty()
    {
        var handler = new GetAdminOrdersQueryHandler(null!);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            handler.Handle(new GetAdminOrdersQuery(51, null, null, null)));
    }

    private sealed class FakeOrderRepository : IOrderRepository
    {
        public int PageSize { get; private set; }
        public string? ContinuationToken { get; private set; }
        public OrderStatus? Status { get; private set; }
        public string? Search { get; private set; }
        public string? CustomerFilter { get; private set; }
        public bool SortAscending { get; private set; }

        public Task AddAsync(Order order, IReadOnlyCollection<OrderStatusHistory> history, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
        public Task SaveAsync(Order order, IReadOnlyCollection<OrderStatusHistory> history, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
        public Task<Order?> GetByIdAsync(string customerId, string orderId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Order?>(null);
        public Task<IReadOnlyList<Order>> GetByCustomerIdAsync(string customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Order>>([]);
        public Task<OrderListingPage> GetPageAsync(string customerId, int pageSize, string? continuationToken, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OrderListingPage([], null));

        public Task<OrderListingPage> GetAdminPageAsync(int pageSize, string? continuationToken, OrderStatus? status, string? search, string? customerFilter, bool sortAscending, CancellationToken cancellationToken = default)
        {
            PageSize = pageSize;
            ContinuationToken = continuationToken;
            Status = status;
            Search = search;
            CustomerFilter = customerFilter;
            SortAscending = sortAscending;
            return Task.FromResult(new OrderListingPage([], null));
        }
    }
}
