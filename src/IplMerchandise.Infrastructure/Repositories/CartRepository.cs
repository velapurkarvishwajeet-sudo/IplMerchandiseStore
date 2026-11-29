
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using Newtonsoft.Json;

namespace IplMerchandise.Infrastructure.Repositories;

/// <summary>
/// Provides Cosmos DB persistence operations for shopping carts.
/// </summary>
public sealed class CartRepository : ICartRepository
{
    private readonly Container _container;

    /// <summary>
    /// Initializes the cart repository.
    /// </summary>
    public CartRepository(
        CosmosClient cosmosClient,
        string databaseName)
    {
        ArgumentNullException.ThrowIfNull(cosmosClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        _container = cosmosClient.GetContainer(databaseName, "Carts");
    }

    /// <inheritdoc />
    public async Task<Cart?> GetByCustomerIdAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);

        var query = _container
            .GetItemLinqQueryable<CartDocument>(
                requestOptions: new QueryRequestOptions
                {
                    PartitionKey = new PartitionKey(customerId)
                })
            .Where(cart => cart.CustomerId == customerId)
            .Take(1)
            .ToFeedIterator();

        while (query.HasMoreResults)
        {
            var response = await query.ReadNextAsync(cancellationToken);
            var document = response.FirstOrDefault();

            if (document is not null)
            {
                return ToDomain(document);
            }
        }

        return null;
    }

    /// <inheritdoc />
    public async Task AddAsync(
        Cart cart,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cart);

        var document = ToDocument(cart);

        try
        {
            await _container.CreateItemAsync(document, new PartitionKey(document.CustomerId), cancellationToken: cancellationToken);
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            var persistedCart = await GetByCustomerIdAsync(cart.CustomerId, cancellationToken);
            if (persistedCart is not null)
            {
                foreach (var mutation in cart.MutationFingerprints)
                {
                    if (persistedCart.HasMutation(mutation.Key, mutation.Value))
                        return;
                }
            }
            throw new InvalidOperationException("A cart was created concurrently; reload it and retry with a new request ID.", exception);
        }
    }

    /// <inheritdoc />
    public async Task SaveAsync(
        Cart cart,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cart);

        var document = ToDocument(cart);

        try
        {
            if (string.IsNullOrWhiteSpace(cart.ETag))
                await _container.UpsertItemAsync(document, new PartitionKey(document.CustomerId), cancellationToken: cancellationToken);
            else
                await _container.ReplaceItemAsync(document, document.Id, new PartitionKey(document.CustomerId), new ItemRequestOptions { IfMatchEtag = cart.ETag }, cancellationToken);
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.PreconditionFailed)
        {
            var persistedCart = await GetByCustomerIdAsync(cart.CustomerId, cancellationToken);
            if (!string.IsNullOrWhiteSpace(cart.LatestMutationRequestId) && persistedCart is not null &&
                persistedCart.MutationFingerprints.TryGetValue(cart.LatestMutationRequestId, out var savedFingerprint) &&
                cart.MutationFingerprints.TryGetValue(cart.LatestMutationRequestId, out var requestedFingerprint))
            {
                if (string.Equals(savedFingerprint, requestedFingerprint, StringComparison.Ordinal))
                    return;
                throw new InvalidOperationException("The request ID was already used with a different cart mutation.", exception);
            }
            throw new StaleWriteException("The cart changed concurrently; reload it and retry with a new request ID.", exception);
        }
    }

    private static CartDocument ToDocument(Cart cart)
    {
        return new CartDocument
        {
            Id = cart.Id,
            CustomerId = cart.CustomerId,
            CreatedAtUtc = cart.CreatedAtUtc,
            UpdatedAtUtc = cart.UpdatedAtUtc,
            MutationFingerprints = new Dictionary<string, string>(cart.MutationFingerprints),
            Items = [.. cart.Items.Select(item => new CartItemDocument
            {
                Id = item.Id,
                FranchiseId = item.FranchiseId,
                ProductId = item.ProductId,
                VariantId = item.VariantId,
                Quantity = item.Quantity,
                UnitPriceAtAdd = item.UnitPriceAtAdd,
                AvailableQuantityAtAdd = item.AvailableQuantityAtAdd
            })]
        };
    }

    private static Cart ToDomain(CartDocument document)
    {
        var items = document.Items.Select(item =>
            CartItem.Restore(
                item.Id,
                item.FranchiseId,
                item.ProductId,
                item.VariantId,
                item.Quantity,
                item.UnitPriceAtAdd,
                item.AvailableQuantityAtAdd));

        return Cart.Restore(
            document.Id,
            document.CustomerId,
            document.CreatedAtUtc,
            document.UpdatedAtUtc,
            items,
            document.ETag,
            document.MutationFingerprints);
    }

    private sealed class CartDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("customerId")]
        public string CustomerId { get; set; } = string.Empty;

        [JsonProperty("createdAtUtc")]
        public DateTime CreatedAtUtc { get; set; }

        [JsonProperty("updatedAtUtc")]
        public DateTime UpdatedAtUtc { get; set; }

        [JsonProperty("_etag", NullValueHandling = NullValueHandling.Ignore)]
        public string? ETag { get; set; }

        [JsonProperty("mutationFingerprints")]
        public Dictionary<string, string> MutationFingerprints { get; set; } = new(StringComparer.Ordinal);

        [JsonProperty("items")]
        public List<CartItemDocument> Items { get; set; } = [];
    }

    private sealed class CartItemDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("franchiseId")]
        public string FranchiseId { get; set; } = string.Empty;

        [JsonProperty("productId")]
        public string ProductId { get; set; } = string.Empty;

        [JsonProperty("variantId")]
        public string VariantId { get; set; } = string.Empty;

        [JsonProperty("quantity")]
        public int Quantity { get; set; }

        [JsonProperty("unitPriceAtAdd")]
        public decimal UnitPriceAtAdd { get; set; }

        [JsonProperty("availableQuantityAtAdd")]
        public int AvailableQuantityAtAdd { get; set; }
    }
}
