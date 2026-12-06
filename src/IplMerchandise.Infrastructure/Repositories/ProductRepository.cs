namespace IplMerchandise.Infrastructure.Repositories;

/// <summary>
/// Provides Cosmos DB persistence operations for merchandise products.
/// </summary>
public sealed class ProductRepository : IProductRepository
{
    private readonly Container _container;

    /// <summary>
    /// Initializes a new instance of the ProductRepository.
    /// </summary>
    public ProductRepository(
        CosmosClient cosmosClient,
        string databaseName)
    {
        ArgumentNullException.ThrowIfNull(cosmosClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        _container = cosmosClient
            .GetDatabase(databaseName)
            .GetContainer("Products");
    }

    /// <inheritdoc />
    public async Task AddAsync(
        Product product,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(product);

        var document = ToDocument(product);

        var batch = _container.CreateTransactionalBatch(new PartitionKey(document.FranchiseId));
        foreach (var variant in product.Variants)
            batch.CreateItem(new SkuRegistrationDocument
            {
                Id = CreateSkuRegistrationId(variant.SKU),
                DocumentType = "SkuRegistration",
                FranchiseId = product.FranchiseId,
                NormalizedSku = variant.SKU.Trim().ToUpperInvariant(),
                ProductId = product.Id,
                VariantId = variant.Id
            });
        batch.CreateItem(document);

        using var response = await batch.ExecuteAsync(cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
            throw new InvalidOperationException("A product ID or SKU already exists within this franchise.");
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Cosmos DB could not create the product and its SKU registrations; status code {(int)response.StatusCode}.");
        var productResponse = response.GetOperationResultAtIndex<ProductDocument>(product.Variants.Count);
        product.SetETag(productResponse.ETag);
    }

    /// <inheritdoc />
    public async Task SaveAsync(Product product, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (string.IsNullOrWhiteSpace(product.ETag))
            throw new InvalidOperationException("A product ETag is required for updates.");

        var document = ToDocument(product);
        ProductDocument existingDocument;
        try
        {
            var read = await _container.ReadItemAsync<ProductDocument>(
                document.Id,
                new PartitionKey(document.FranchiseId),
                cancellationToken: cancellationToken);
            existingDocument = read.Resource;
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new KeyNotFoundException("Product was not found in the specified franchise.", exception);
        }

        var newRegistrations = new List<SkuRegistrationDocument>();
        foreach (var variant in product.Variants)
        {
            var existingVariant = existingDocument.Variants.FirstOrDefault(
                item => item.Id.Equals(variant.Id, StringComparison.OrdinalIgnoreCase));
            if (existingVariant is not null &&
                existingVariant.SKU.Equals(variant.SKU, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var registrationId = CreateSkuRegistrationId(variant.SKU);
            try
            {
                var existingRegistration = await _container.ReadItemAsync<SkuRegistrationDocument>(
                    registrationId,
                    new PartitionKey(document.FranchiseId),
                    cancellationToken: cancellationToken);
                if (existingRegistration.Resource.ProductId != product.Id ||
                    existingRegistration.Resource.VariantId != variant.Id)
                {
                    throw new InvalidOperationException(
                        "A product variant SKU already exists within this franchise.");
                }
            }
            catch (CosmosException exception) when (
                exception.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                newRegistrations.Add(new SkuRegistrationDocument
                {
                    Id = registrationId,
                    DocumentType = "SkuRegistration",
                    FranchiseId = document.FranchiseId,
                    NormalizedSku = variant.SKU.Trim().ToUpperInvariant(),
                    ProductId = product.Id,
                    VariantId = variant.Id
                });
            }
        }

        var batch = _container.CreateTransactionalBatch(new PartitionKey(document.FranchiseId));
        foreach (var registration in newRegistrations)
            batch.CreateItem(registration);
        batch.ReplaceItem(
            document.Id,
            document,
            new TransactionalBatchItemRequestOptions { IfMatchEtag = product.ETag });

        using var response = await batch.ExecuteAsync(cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
            throw new InvalidOperationException("A product variant SKU already exists within this franchise.");
        if (response.StatusCode == System.Net.HttpStatusCode.PreconditionFailed)
            throw new StaleWriteException(
                "The product changed after it was read. Reload it and retry with its current ETag.");
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                $"Cosmos DB could not update the product and its SKU registrations; status code {(int)response.StatusCode}.");

        var productResponse = response.GetOperationResultAtIndex<ProductDocument>(newRegistrations.Count);
        product.SetETag(productResponse.ETag);
    }

    /// <inheritdoc />
    public async Task<Product?> GetByIdAsync(
        string franchiseId,
        string productId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        try
        {
            var response = await _container.ReadItemAsync<ProductDocument>(
                productId,
                new PartitionKey(franchiseId),
                cancellationToken: cancellationToken);

            response.Resource.ETag = response.ETag;
            return ToDomain(response.Resource);
        }
        catch (CosmosException exception)
            when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Product>> GetByIdsAsync(
        string franchiseId,
        IReadOnlyCollection<string> productIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);
        ArgumentNullException.ThrowIfNull(productIds);
        if (productIds.Count == 0)
            return [];

        var ids = productIds.Distinct(StringComparer.Ordinal).ToArray();
        var query = _container.GetItemLinqQueryable<ProductDocument>(
                requestOptions: new QueryRequestOptions { PartitionKey = new PartitionKey(franchiseId) })
            .Where(product =>
                (product.DocumentType == "Product" || product.Name != null) &&
                product.FranchiseId == franchiseId &&
                ids.Contains(product.Id));

        using var iterator = query.ToFeedIterator();
        var products = new List<Product>();
        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync(cancellationToken);
            products.AddRange(response.Select(ToDomain));
        }
        return products;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Product>> GetByFranchiseAsync(
        string? franchiseId,
        bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var requestOptions = string.IsNullOrWhiteSpace(franchiseId)
            ? new QueryRequestOptions()
            : new QueryRequestOptions { PartitionKey = new PartitionKey(franchiseId) };

        IQueryable<ProductDocument> query = _container
            .GetItemLinqQueryable<ProductDocument>(requestOptions: requestOptions)
            .Where(product => product.DocumentType == "Product" || product.Name != null);

        if (!string.IsNullOrWhiteSpace(franchiseId))
            query = query.Where(product => product.FranchiseId == franchiseId);
        if (activeOnly)
            query = query.Where(product => product.IsActive);

        var orderedQuery = query.OrderBy(product => product.Name);

        using var iterator = orderedQuery.ToFeedIterator();

        var products = new List<Product>();

        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync(cancellationToken);

            products.AddRange(
                response.Select(ToDomain));
        }

        return products;
    }

    /// <inheritdoc />
    public async Task<ProductListingPage> GetPageAsync(
        string? franchiseId,
        string? productType,
        string? search,
        int pageSize,
        string? continuationToken,
        bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        if (pageSize is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 100.");

        var requestOptions = new QueryRequestOptions { MaxItemCount = pageSize };
        if (!string.IsNullOrWhiteSpace(franchiseId))
            requestOptions.PartitionKey = new PartitionKey(franchiseId);

        IQueryable<ProductDocument> query = _container.GetItemLinqQueryable<ProductDocument>(
            continuationToken: continuationToken,
            requestOptions: requestOptions)
            .Where(product => product.DocumentType == "Product" || product.Name != null);

        if (!string.IsNullOrWhiteSpace(franchiseId))
            query = query.Where(product => product.FranchiseId == franchiseId);
        if (activeOnly)
            query = query.Where(product => product.IsActive);
        if (!string.IsNullOrWhiteSpace(productType))
        {
            var normalizedType = productType.Trim().ToLowerInvariant();
            query = query.Where(product => product.ProductType.ToLower() == normalizedType);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim().ToLowerInvariant();
            query = query.Where(product => product.Name.ToLower().Contains(normalizedSearch));
        }

        var iterator = query.OrderBy(product => product.Name).ThenBy(product => product.Id).ToFeedIterator();
        if (!iterator.HasMoreResults)
            return new ProductListingPage([], null);

        FeedResponse<ProductDocument> response;
        try
        {
            response = await iterator.ReadNextAsync(cancellationToken);
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            throw new ArgumentException("The continuation token is invalid or does not match the supplied filters.", nameof(continuationToken), exception);
        }
        var products = response.Select(ToDomain).ToArray();
        return new ProductListingPage(products, response.ContinuationToken);
    }

    /// <inheritdoc />
    public async Task<ProductListingPage> GetAdminPageAsync(
        int pageSize,
        string? continuationToken,
        string? search,
        string? productType,
        string? franchiseId,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        if (pageSize is < 1 or > 50)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 50.");

        var requestOptions = new QueryRequestOptions { MaxItemCount = pageSize };
        if (!string.IsNullOrWhiteSpace(franchiseId))
            requestOptions.PartitionKey = new PartitionKey(franchiseId);

        IQueryable<ProductDocument> query = _container.GetItemLinqQueryable<ProductDocument>(
            continuationToken: continuationToken,
            requestOptions: requestOptions)
            .Where(product => product.DocumentType == "Product" || product.Name != null);

        if (!string.IsNullOrWhiteSpace(franchiseId))
            query = query.Where(product => product.FranchiseId == franchiseId);
        if (isActive.HasValue)
            query = query.Where(product => product.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(productType))
        {
            var normalizedType = productType.Trim().ToLowerInvariant();
            query = query.Where(product => product.ProductType.ToLower() == normalizedType);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim().ToLowerInvariant();
            query = query.Where(product =>
                product.Name.ToLower().Contains(normalizedSearch) ||
                product.ProductType.ToLower().Contains(normalizedSearch) ||
                product.Variants.Any(variant =>
                    variant.SKU.ToLower().Contains(normalizedSearch) ||
                    (variant.Size != null && variant.Size.ToLower().Contains(normalizedSearch))));
        }

        using var iterator = query.OrderBy(product => product.Name).ThenBy(product => product.Id).ToFeedIterator();
        if (!iterator.HasMoreResults)
            return new ProductListingPage([], null);

        FeedResponse<ProductDocument> response;
        try
        {
            response = await iterator.ReadNextAsync(cancellationToken);
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            throw new ArgumentException("The continuation token is invalid or does not match the supplied filters.", nameof(continuationToken), exception);
        }

        return new ProductListingPage(
            response.Select(ToDomain).ToArray(),
            response.ContinuationToken);
    }

    private static ProductDocument ToDocument(Product product)
    {
        return new ProductDocument
        {
            Id = product.Id,
            DocumentType = "Product",
            FranchiseId = product.FranchiseId,
            Name = product.Name,
            Description = product.Description,
            ImageUrl = product.ImageUrl,
            ProductType = product.ProductType,
            Variants = [.. product.Variants
                .Select(variant => new ProductVariantDocument
                {
                    Id = variant.Id,
                    SKU = variant.SKU,
                    Size = variant.Size,
                    EditionSize = variant.EditionSize,
                    IsActive = variant.IsActive
                })],
            Price = product.Price,
            IsActive = product.IsActive,
            CreatedAtUtc = product.CreatedAtUtc,
            UpdatedAtUtc = product.UpdatedAtUtc
        };
    }

    private static Product ToDomain(ProductDocument document)
    {
        var variants = document.Variants
        .Select(variant => new ProductVariant(
            variant.Id,
            variant.SKU,
            variant.Size,
            variant.EditionSize,
            variant.IsActive))
        .ToList();

        return new Product(
            document.Id,
            document.FranchiseId,
            document.Name,
            document.Description,
            document.ProductType,
            variants,
            document.Price,
            document.IsActive,
            document.ImageUrl,
            document.ETag);
    }

    private static string CreateSkuRegistrationId(string sku)
    {
        var normalized = sku.Trim().ToUpperInvariant();
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(normalized));
        return $"sku-{Convert.ToHexString(hash).ToLowerInvariant()}";
    }

    private sealed class SkuRegistrationDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;
        [JsonProperty("documentType")]
        public string DocumentType { get; set; } = string.Empty;
        [JsonProperty("franchiseId")]
        public string FranchiseId { get; set; } = string.Empty;
        [JsonProperty("normalizedSku")]
        public string NormalizedSku { get; set; } = string.Empty;
        [JsonProperty("productId")]
        public string ProductId { get; set; } = string.Empty;
        [JsonProperty("variantId")]
        public string VariantId { get; set; } = string.Empty;
    }

    private sealed class ProductDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;
        [JsonProperty("documentType")]
        public string? DocumentType { get; set; }

        [JsonProperty("franchiseId")]
        public string FranchiseId { get; set; } = string.Empty;

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonProperty("imageUrl")]
        public string? ImageUrl { get; set; }

        [JsonProperty("productType")]
        public string ProductType { get; set; } = string.Empty;

        [JsonProperty("variants")]
        public List<ProductVariantDocument> Variants { get; set; } = [];

        [JsonProperty("price")]
        public decimal Price { get; set; }

        [JsonProperty("isActive")]
        public bool IsActive { get; set; }

        [JsonProperty("createdAtUtc")]
        public DateTime CreatedAtUtc { get; set; }

        [JsonProperty("updatedAtUtc")]
        public DateTime UpdatedAtUtc { get; set; }

        [JsonProperty("_etag", NullValueHandling = NullValueHandling.Ignore)]
        public string? ETag { get; set; }
    }

    private sealed class ProductVariantDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("sku")]
        public string SKU { get; set; } = string.Empty;

        [JsonProperty("size")]
        public string? Size { get; set; }

        [JsonProperty("editionSize")]
        public int? EditionSize { get; set; }

        [JsonProperty("isActive")]
        public bool IsActive { get; set; }
    }
}
