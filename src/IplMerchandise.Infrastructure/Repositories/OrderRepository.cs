using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using Newtonsoft.Json;

namespace IplMerchandise.Infrastructure.Repositories;

/// <summary>Provides Cosmos persistence for customer orders.</summary>
public sealed class OrderRepository : IOrderRepository
{
    private readonly Container _container;

    /// <summary>Initializes the order repository.</summary>
    public OrderRepository(CosmosClient client, string databaseName)
    {
        _container = client.GetDatabase(databaseName).GetContainer("Orders");
    }

    /// <inheritdoc />
    public async Task AddAsync(Order order, IReadOnlyCollection<IplMerchandise.Domain.Entities.OrderStatusHistory> history, CancellationToken cancellationToken = default)
    {
        var document = ToDocument(order, history);
        await _container.CreateItemAsync(document, new PartitionKey(order.CustomerId), cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task SaveAsync(Order order, IReadOnlyCollection<IplMerchandise.Domain.Entities.OrderStatusHistory> history, CancellationToken cancellationToken = default)
    {
        await _container.UpsertItemAsync(ToDocument(order, history), new PartitionKey(order.CustomerId), cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Order?> GetByIdAsync(string customerId, string orderId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _container.ReadItemAsync<OrderDocument>(orderId, new PartitionKey(customerId), cancellationToken: cancellationToken);
            return ToDomain(response.Resource);
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound) { return null; }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Order>> GetByCustomerIdAsync(string customerId, CancellationToken cancellationToken = default)
    {
        var query = _container.GetItemLinqQueryable<OrderDocument>(requestOptions: new QueryRequestOptions { PartitionKey = new PartitionKey(customerId) })
            .Where(order => order.CustomerId == customerId)
            .OrderByDescending(order => order.CreatedAtUtc)
            .ToFeedIterator();
        var result = new List<Order>();
        while (query.HasMoreResults)
        {
            var page = await query.ReadNextAsync(cancellationToken);
            result.AddRange(page.Select(ToDomain));
        }
        return result;
    }

    /// <inheritdoc />
    public async Task<OrderListingPage> GetPageAsync(string customerId, int pageSize, string? continuationToken, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default)
    {
        if (pageSize is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 100.");

        var query = _container.GetItemLinqQueryable<OrderDocument>(
            continuationToken: continuationToken,
            requestOptions: new QueryRequestOptions { PartitionKey = new PartitionKey(customerId), MaxItemCount = pageSize })
            .Where(order => order.CustomerId == customerId);
        if (fromUtc.HasValue)
            query = query.Where(order => order.CreatedAtUtc >= fromUtc.Value);
        if (toUtc.HasValue)
            query = query.Where(order => order.CreatedAtUtc <= toUtc.Value);

        var iterator = query.OrderByDescending(order => order.CreatedAtUtc).ThenByDescending(order => order.Id).ToFeedIterator();
        if (!iterator.HasMoreResults)
            return new OrderListingPage([], null);
        FeedResponse<OrderDocument> response;
        try
        {
            response = await iterator.ReadNextAsync(cancellationToken);
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            throw new ArgumentException("The continuation token is invalid or does not match the supplied customer/date filters.", nameof(continuationToken), exception);
        }
        return new OrderListingPage(response.Select(ToDomain).ToArray(), response.ContinuationToken);
    }

    /// <inheritdoc />
    public async Task<OrderListingPage> GetAdminPageAsync(
        int pageSize,
        string? continuationToken,
        OrderStatus? status,
        string? search,
        string? customerFilter,
        bool sortAscending,
        CancellationToken cancellationToken = default)
    {
        if (pageSize is < 1 or > 50)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 50.");

        var query = _container.GetItemLinqQueryable<OrderDocument>(
                continuationToken: continuationToken,
                requestOptions: new QueryRequestOptions { MaxItemCount = pageSize })
            .Where(order => order.CustomerId != null);
        if (status.HasValue)
            query = query.Where(order => order.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim().ToLowerInvariant();
            query = query.Where(order =>
                order.Id.ToLower().Contains(normalizedSearch) ||
                order.OrderNumber.ToLower().Contains(normalizedSearch) ||
                order.CustomerId.ToLower().Contains(normalizedSearch));
        }
        if (!string.IsNullOrWhiteSpace(customerFilter))
        {
            var normalizedCustomer = customerFilter.Trim().ToLowerInvariant();
            query = query.Where(order =>
                order.CustomerId.ToLower().Contains(normalizedCustomer) ||
                order.ShippingAddress.RecipientName.ToLower().Contains(normalizedCustomer));
        }

        var orderedQuery = sortAscending
            ? query.OrderBy(order => order.CreatedAtUtc).ThenBy(order => order.Id)
            : query.OrderByDescending(order => order.CreatedAtUtc).ThenByDescending(order => order.Id);
        var iterator = orderedQuery.ToFeedIterator();
        if (!iterator.HasMoreResults)
            return new OrderListingPage([], null);

        FeedResponse<OrderDocument> response;
        try
        {
            response = await iterator.ReadNextAsync(cancellationToken);
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            throw new ArgumentException(
                "The continuation token is invalid or does not match the supplied order filters.",
                nameof(continuationToken),
                exception);
        }

        return new OrderListingPage(response.Select(ToDomain).ToArray(), response.ContinuationToken);
    }

    private static OrderDocument ToDocument(Order order, IReadOnlyCollection<IplMerchandise.Domain.Entities.OrderStatusHistory> history) => new()
    {
        Id = order.Id,
        CustomerId = order.CustomerId,
        OrderNumber = order.OrderNumber,
        Items = [.. order.Items.Select(item => new OrderItemDocument { Id = item.Id, FranchiseId = item.FranchiseId, ProductId = item.ProductId, ProductName = item.ProductName, VariantId = item.VariantId, SKU = item.SKU, Size = item.Size, Quantity = item.Quantity, UnitPrice = item.UnitPrice })],
        ShippingAddress = new OrderAddressDocument { RecipientName = order.ShippingAddress.RecipientName, PhoneNumber = order.ShippingAddress.PhoneNumber, AddressLine1 = order.ShippingAddress.AddressLine1, AddressLine2 = order.ShippingAddress.AddressLine2, City = order.ShippingAddress.City, StateCode = order.ShippingAddress.StateCode, PostalCode = order.ShippingAddress.PostalCode, Country = order.ShippingAddress.Country },
        Status = order.Status,
        PaymentMethod = order.PaymentMethod,
        PaymentStatus = order.PaymentStatus,
        ShippingCharge = order.ShippingCharge,
        CreatedAtUtc = order.CreatedAtUtc,
        UpdatedAtUtc = order.UpdatedAtUtc,
        StatusHistory = [.. history.Select(item => new StatusHistoryDocument { Id = item.Id, OrderId = item.OrderId, PreviousStatus = item.PreviousStatus, NewStatus = item.NewStatus, Remarks = item.Remarks, ChangedAtUtc = item.ChangedAtUtc })]
    };

    private static Order ToDomain(OrderDocument document)
    {
        var items = document.Items.Select(item => OrderItem.Restore(item.Id, item.FranchiseId, item.ProductId, item.ProductName, item.VariantId, item.SKU, item.Size, item.Quantity, item.UnitPrice));
        var address = new OrderShippingAddress(document.ShippingAddress.RecipientName, document.ShippingAddress.PhoneNumber, document.ShippingAddress.AddressLine1, document.ShippingAddress.AddressLine2, document.ShippingAddress.City, document.ShippingAddress.StateCode, document.ShippingAddress.PostalCode);
        var order = Order.Restore(document.Id, document.CustomerId, document.OrderNumber, items, address, document.Status, document.PaymentMethod, document.PaymentStatus, document.ShippingCharge, document.CreatedAtUtc, document.UpdatedAtUtc);
        var history = document.StatusHistory.Select(item => IplMerchandise.Domain.Entities.OrderStatusHistory.Restore(item.Id, item.OrderId, item.PreviousStatus, item.NewStatus, item.Remarks, item.ChangedAtUtc));
        order.RestoreStatusHistory(history);
        return order;
    }

    private sealed class OrderDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;
        [JsonProperty("customerId")]
        public string CustomerId { get; set; } = string.Empty;
        [JsonProperty("orderNumber")]
        public string OrderNumber { get; set; } = string.Empty;
        [JsonProperty("items")]
        public List<OrderItemDocument> Items { get; set; } = [];
        [JsonProperty("shippingAddress")]
        public OrderAddressDocument ShippingAddress { get; set; } = new();
        [JsonProperty("status")]
        public OrderStatus Status { get; set; }
        [JsonProperty("paymentMethod")]
        public PaymentMethod PaymentMethod { get; set; }
        [JsonProperty("paymentStatus")]
        public PaymentStatus PaymentStatus { get; set; }
        [JsonProperty("shippingCharge")]
        public decimal ShippingCharge { get; set; }
        [JsonProperty("createdAtUtc")]
        public DateTime CreatedAtUtc { get; set; }
        [JsonProperty("updatedAtUtc")]
        public DateTime UpdatedAtUtc { get; set; }
        [JsonProperty("statusHistory")]
        public List<StatusHistoryDocument> StatusHistory { get; set; } = [];
    }

    private sealed class OrderItemDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;
        [JsonProperty("franchiseId")]
        public string FranchiseId { get; set; } = string.Empty;
        [JsonProperty("productId")]
        public string ProductId { get; set; } = string.Empty;
        [JsonProperty("productName")]
        public string ProductName { get; set; } = string.Empty;
        [JsonProperty("variantId")]
        public string VariantId { get; set; } = string.Empty;
        [JsonProperty("sku")]
        public string SKU { get; set; } = string.Empty;
        [JsonProperty("size")]
        public string Size { get; set; } = string.Empty;
        [JsonProperty("quantity")]
        public int Quantity { get; set; }
        [JsonProperty("unitPrice")]
        public decimal UnitPrice { get; set; }
    }

    private sealed class OrderAddressDocument
    {
        [JsonProperty("recipientName")]
        public string RecipientName { get; set; } = string.Empty;
        [JsonProperty("phoneNumber")]
        public string PhoneNumber { get; set; } = string.Empty;
        [JsonProperty("addressLine1")]
        public string AddressLine1 { get; set; } = string.Empty;
        [JsonProperty("addressLine2")]
        public string? AddressLine2 { get; set; }
        [JsonProperty("city")]
        public string City { get; set; } = string.Empty;
        [JsonProperty("stateCode")]
        public string StateCode { get; set; } = string.Empty;
        [JsonProperty("postalCode")]
        public string PostalCode { get; set; } = string.Empty;
        [JsonProperty("country")]
        public string Country { get; set; } = string.Empty;
    }

    private sealed class StatusHistoryDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;
        [JsonProperty("orderId")]
        public string OrderId { get; set; } = string.Empty;
        [JsonProperty("previousStatus")]
        public OrderStatus? PreviousStatus { get; set; }
        [JsonProperty("newStatus")]
        public OrderStatus NewStatus { get; set; }
        [JsonProperty("remarks")]
        public string? Remarks { get; set; }
        [JsonProperty("changedAtUtc")]
        public DateTime ChangedAtUtc { get; set; }
    }
}
