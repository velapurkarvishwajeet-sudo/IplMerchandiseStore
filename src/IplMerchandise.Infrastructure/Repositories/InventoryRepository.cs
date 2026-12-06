namespace IplMerchandise.Infrastructure.Repositories;

/// <summary>
/// Provides Cosmos DB persistence operations for inventory and inventory audits.
/// </summary>
public sealed class InventoryRepository : IInventoryRepository
{
    private const string InventoryItemDocumentType = "InventoryItem";

    private readonly Container _inventoryContainer;
    private readonly Container _inventoryAuditsContainer;

    /// <summary>
    /// Initializes a new instance of the InventoryRepository.
    /// </summary>
    public InventoryRepository(
        CosmosClient cosmosClient,
        string databaseName)
    {
        ArgumentNullException.ThrowIfNull(cosmosClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        var database = cosmosClient.GetDatabase(databaseName);

        _inventoryContainer = database.GetContainer("Inventory");
        _inventoryAuditsContainer = database.GetContainer("InventoryAudits");
    }

    /// <inheritdoc />
    public async Task<InventoryItem?> GetByProductAndVariantAsync(
        string franchiseId,
        string productId,
        string variantId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);
        ArgumentException.ThrowIfNullOrWhiteSpace(variantId);

        var query = _inventoryContainer
            .GetItemLinqQueryable<InventoryDocument>(
                requestOptions: new QueryRequestOptions
                {
                    PartitionKey = new PartitionKey(franchiseId)
                })
            .Where(item =>
                item.DocumentType == InventoryItemDocumentType &&
                item.FranchiseId == franchiseId &&
                item.ProductId == productId &&
                item.VariantId == variantId)
            .Take(1);

        using var iterator = query.ToFeedIterator();

        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync(cancellationToken);

            if (response.Count > 0)
            {
                return ToDomain(response.First());
            }
        }

        return null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<InventoryItem>> GetByProductVariantsAsync(
        string franchiseId,
        IReadOnlyCollection<(string ProductId, string VariantId)> variants,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);
        ArgumentNullException.ThrowIfNull(variants);
        if (variants.Count == 0)
            return [];

        var productIds = variants.Select(item => item.ProductId).Distinct(StringComparer.Ordinal).ToArray();
        var variantIds = variants.Select(item => item.VariantId).Distinct(StringComparer.Ordinal).ToArray();
        var requestedVariants = variants.ToHashSet();
        var query = _inventoryContainer.GetItemLinqQueryable<InventoryDocument>(
                requestOptions: new QueryRequestOptions { PartitionKey = new PartitionKey(franchiseId) })
            .Where(item => item.DocumentType == InventoryItemDocumentType &&
                item.FranchiseId == franchiseId &&
                productIds.Contains(item.ProductId) &&
                variantIds.Contains(item.VariantId));

        using var iterator = query.ToFeedIterator();
        var inventoryItems = new List<InventoryItem>();
        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync(cancellationToken);
            inventoryItems.AddRange(response
                .Where(item => requestedVariants.Contains((item.ProductId, item.VariantId)))
                .Select(ToDomain));
        }
        return inventoryItems;
    }

    /// <inheritdoc />
    public async Task SaveAsync(
        InventoryItem inventoryItem,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inventoryItem);

        var document = ToDocument(inventoryItem);
        var partitionKey = new PartitionKey(document.FranchiseId);
        try
        {
            var response = inventoryItem.ETag is null
                ? await _inventoryContainer.CreateItemAsync(
                    document,
                    partitionKey,
                    cancellationToken: cancellationToken)
                : await _inventoryContainer.ReplaceItemAsync(
                    document,
                    document.Id,
                    partitionKey,
                    new ItemRequestOptions { IfMatchEtag = inventoryItem.ETag },
                    cancellationToken);

            inventoryItem.SetETag(response.ETag);
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.PreconditionFailed)
        {
            throw new StaleWriteException("Inventory changed after it was read. Reload it and retry with its current ETag.", exception);
        }
    }

    /// <inheritdoc />
    public async Task AddAuditAsync(
        InventoryAudit audit,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(audit);

        var document = ToAuditDocument(audit);

        await _inventoryAuditsContainer.CreateItemAsync(
            document,
            new PartitionKey(document.FranchiseId),
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<InventoryItem>> GetByFranchiseAsync(
        string franchiseId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);

        var query = _inventoryContainer
            .GetItemLinqQueryable<InventoryDocument>(
                requestOptions: new QueryRequestOptions
                {
                    PartitionKey = new PartitionKey(franchiseId)
                })
            .Where(item =>
                item.DocumentType == InventoryItemDocumentType &&
                item.FranchiseId == franchiseId)
            .OrderBy(item => item.ProductId);

        using var iterator = query.ToFeedIterator();

        var inventoryItems = new List<InventoryItem>();

        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync(cancellationToken);

            inventoryItems.AddRange(
                response.Select(ToDomain));
        }

        return inventoryItems;
    }

    /// <inheritdoc />
    public async Task<CursorListingPage<InventoryItem>> GetByFranchisePageAsync(
        string franchiseId,
        int pageSize,
        string? continuationToken,
        string? search,
        IReadOnlyCollection<string> matchingProductIds,
        IReadOnlyCollection<string> matchingVariantIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);
        ArgumentNullException.ThrowIfNull(matchingProductIds);
        ArgumentNullException.ThrowIfNull(matchingVariantIds);
        if (pageSize is < 1 or > 50)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 50.");

        var query = _inventoryContainer
            .GetItemLinqQueryable<InventoryDocument>(
                continuationToken: continuationToken,
                requestOptions: new QueryRequestOptions
                {
                    PartitionKey = new PartitionKey(franchiseId),
                    MaxItemCount = pageSize
                })
            .Where(item =>
                item.DocumentType == InventoryItemDocumentType &&
                item.FranchiseId == franchiseId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim().ToLowerInvariant();
            var matchingProducts = matchingProductIds.ToArray();
            var matchingVariants = matchingVariantIds.ToArray();
            query = query.Where(item =>
                item.ProductId.ToLower().Contains(normalizedSearch) ||
                item.VariantId.ToLower().Contains(normalizedSearch) ||
                matchingProducts.Contains(item.ProductId) ||
                matchingVariants.Contains(item.VariantId));
        }

        using var iterator = query.OrderBy(item => item.ProductId).ToFeedIterator();
        if (!iterator.HasMoreResults)
            return new CursorListingPage<InventoryItem>([], null);

        FeedResponse<InventoryDocument> response;
        try
        {
            response = await iterator.ReadNextAsync(cancellationToken);
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            throw new ArgumentException("The continuation token is invalid or does not match the supplied filters.", nameof(continuationToken), exception);
        }

        return new CursorListingPage<InventoryItem>(
            response.Select(ToDomain).ToArray(),
            response.ContinuationToken);
    }

    private static InventoryDocument ToDocument(InventoryItem inventoryItem)
    {
        return new InventoryDocument
        {
            Id = inventoryItem.Id,
            DocumentType = InventoryItemDocumentType,
            FranchiseId = inventoryItem.FranchiseId,
            ProductId = inventoryItem.ProductId,
            VariantId = inventoryItem.VariantId,
            OnHandQuantity = inventoryItem.OnHandQuantity,
            ReservedQuantity = inventoryItem.ReservedQuantity,
            EditionSize = inventoryItem.EditionSize,
            TotalProducedQuantity = inventoryItem.TotalProducedQuantity,
            UpdatedAtUtc = inventoryItem.UpdatedAtUtc
        };
    }

    private static InventoryItem ToDomain(InventoryDocument document)
    {
        return new InventoryItem(
            document.Id,
            document.FranchiseId,
            document.ProductId,
            document.VariantId,
            document.OnHandQuantity,
            document.ReservedQuantity,
            document.EditionSize,
            document.TotalProducedQuantity,
            document.ETag);
    }

    private static InventoryAuditDocument ToAuditDocument(
        InventoryAudit audit)
    {
        return new InventoryAuditDocument
        {
            Id = audit.Id,
            FranchiseId = audit.FranchiseId,
            ProductId = audit.ProductId,
            VariantId = audit.VariantId,
            PreviousQuantity = audit.PreviousQuantity,
            NewQuantity = audit.NewQuantity,
            ChangeReason = audit.ChangeReason,
            Remarks = audit.Remarks,
            ReferenceId = audit.ReferenceId,
            ChangedBy = audit.ChangedBy,
            ChangedAtUtc = audit.ChangedAtUtc
        };
    }

    private sealed class InventoryDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("documentType")]
        public string DocumentType { get; set; } = string.Empty;

        [JsonProperty("franchiseId")]
        public string FranchiseId { get; set; } = string.Empty;

        [JsonProperty("productId")]
        public string ProductId { get; set; } = string.Empty;

        [JsonProperty("variantId")]
        public string VariantId { get; set; } = string.Empty;

        [JsonProperty("onHandQuantity")]
        public int OnHandQuantity { get; set; }

        [JsonProperty("reservedQuantity")]
        public int ReservedQuantity { get; set; }

        [JsonProperty("editionSize")]
        public int? EditionSize { get; set; }

        [JsonProperty("totalProducedQuantity")]
        public int? TotalProducedQuantity { get; set; }

        [JsonProperty("_etag", NullValueHandling = NullValueHandling.Ignore)]
        public string? ETag { get; set; }

        [JsonProperty("updatedAtUtc")]
        public DateTime UpdatedAtUtc { get; set; }
    }

    private sealed class InventoryAuditDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("franchiseId")]
        public string FranchiseId { get; set; } = string.Empty;

        [JsonProperty("productId")]
        public string ProductId { get; set; } = string.Empty;

        [JsonProperty("variantId")]
        public string VariantId { get; set; } = string.Empty;

        [JsonProperty("previousQuantity")]
        public int PreviousQuantity { get; set; }

        [JsonProperty("newQuantity")]
        public int NewQuantity { get; set; }

        [JsonProperty("changeReason")]
        public Domain.Enums.InventoryChangeReason ChangeReason { get; set; }

        [JsonProperty("remarks")]
        public string? Remarks { get; set; }

        [JsonProperty("referenceId")]
        public string? ReferenceId { get; set; }

        [JsonProperty("changedBy")]
        public string ChangedBy { get; set; } = string.Empty;

        [JsonProperty("changedAtUtc")]
        public DateTime ChangedAtUtc { get; set; }
    }
}
