using System.Security.Cryptography;
using System.Text;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Infrastructure.Repositories;

/// <summary>Provides conditional Cosmos stock reservation persistence.</summary>
public sealed class InventoryReservationRepository : IInventoryReservationRepository
{
    private readonly Container _inventoryContainer;
    private readonly Container _auditContainer;

    /// <summary>Initializes the inventory reservation repository.</summary>
    public InventoryReservationRepository(CosmosClient client, string databaseName)
    {
        var database = client.GetDatabase(databaseName);
        _inventoryContainer = database.GetContainer("Inventory");
        _auditContainer = database.GetContainer("InventoryAudits");
    }

    /// <inheritdoc />
    public async Task<InventoryReservation?> ReserveAsync(string franchiseId, string productId, string orderId, string variantId, int quantity, CancellationToken cancellationToken = default)
    {
        var reservationId = CreateReservationId(franchiseId, productId, orderId, variantId);
        var existingReservation = await GetByIdAsync(franchiseId, reservationId, cancellationToken);

        if (existingReservation is not null)
        {
            if (existingReservation.OrderId != orderId || existingReservation.Quantity != quantity)
                throw new InvalidOperationException("The deterministic reservation ID is already bound to different checkout data.");

            if (existingReservation.Status == InventoryReservationStatus.Released) return null;

            await WriteAuditOnceAsync(existingReservation, "Reserve", cancellationToken);
            return existingReservation;
        }

        var inventory = await ReadInventoryAsync(franchiseId, productId, variantId, cancellationToken);
        if (inventory is null || inventory.SellableQuantity < quantity) return null;

        var domain = new InventoryItem(inventory.Id,
            inventory.FranchiseId,
            inventory.ProductId,
            inventory.VariantId,
            inventory.OnHandQuantity,
            inventory.ReservedQuantity,
            inventory.EditionSize,
            inventory.TotalProducedQuantity,
            inventory.ETag);

        domain.ReserveStock(quantity);

        var reservation = new InventoryReservation(
            reservationId,
            franchiseId,
            productId,
            orderId,
            variantId,
            quantity,
            DateTime.UtcNow.AddMinutes(30));

        var batch = _inventoryContainer.CreateTransactionalBatch(new PartitionKey(franchiseId))
            .ReplaceItem(inventory.Id, ToInventoryDocument(domain, inventory.ETag), new TransactionalBatchItemRequestOptions { IfMatchEtag = inventory.ETag })
            .CreateItem(ToReservationDocument(reservation));

        using var batchResponse = await batch.ExecuteAsync(cancellationToken);

        if (!batchResponse.IsSuccessStatusCode)
        {
            if (batchResponse.StatusCode is System.Net.HttpStatusCode.PreconditionFailed or System.Net.HttpStatusCode.Conflict)
                return null;
            ThrowBatchFailure(batchResponse, "reserve inventory");
        }

        await WriteAuditOnceAsync(reservation, "Reserve", cancellationToken);
        return reservation;
    }

    /// <inheritdoc />
    public async Task ReleaseAsync(InventoryReservation reservation, CancellationToken cancellationToken = default)
    {
        var current = await ReadReservationDocumentAsync(reservation.FranchiseId, reservation.Id, cancellationToken);

        if (current.Status == InventoryReservationStatus.Released) return;

        if (current.Status != InventoryReservationStatus.Reserved)
            throw new InvalidOperationException("Only active reservations can be released.");

        var inventory = await ReadInventoryAsync(reservation.FranchiseId, reservation.ProductId, reservation.VariantId, cancellationToken)
            ?? throw new InvalidOperationException("Cannot release a reservation without inventory state.");

        var domain = new InventoryItem(inventory.Id,
            inventory.FranchiseId,
            inventory.ProductId,
            inventory.VariantId,
            inventory.OnHandQuantity,
            inventory.ReservedQuantity,
            inventory.EditionSize,
            inventory.TotalProducedQuantity,
            inventory.ETag);

        domain.ReleaseReservation(current.Quantity);

        var reservationDomain = ToDomain(current);
        reservationDomain.Release();

        var batch = _inventoryContainer.CreateTransactionalBatch(new PartitionKey(reservation.FranchiseId))
            .ReplaceItem(inventory.Id, ToInventoryDocument(domain, inventory.ETag), new TransactionalBatchItemRequestOptions { IfMatchEtag = inventory.ETag })
            .ReplaceItem(current.Id, ToReservationDocument(reservationDomain), new TransactionalBatchItemRequestOptions { IfMatchEtag = current.ETag });

        using var response = await batch.ExecuteAsync(cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.PreconditionFailed)
            throw new StaleWriteException("Inventory changed concurrently while releasing the reservation.");

        ThrowBatchFailure(response, "release inventory reservation");
        reservation.Release();
    }

    /// <inheritdoc />
    public async Task CommitAsync(InventoryReservation reservation, CancellationToken cancellationToken = default)
    {
        var current = await ReadReservationDocumentAsync(reservation.FranchiseId, reservation.Id, cancellationToken);
        if (current.Status == InventoryReservationStatus.Committed)
        {
            await WriteAuditOnceAsync(reservation, "Commit", cancellationToken);
            return;
        }
        if (current.Status != InventoryReservationStatus.Reserved)
            throw new InvalidOperationException("Only active reservations can be committed.");

        var inventory = await ReadInventoryAsync(reservation.FranchiseId, reservation.ProductId, reservation.VariantId, cancellationToken)
            ?? throw new InvalidOperationException("Cannot commit a reservation without inventory state.");
        var domain = new InventoryItem(inventory.Id, inventory.FranchiseId, inventory.ProductId, inventory.VariantId, inventory.OnHandQuantity, inventory.ReservedQuantity, inventory.EditionSize, inventory.TotalProducedQuantity, inventory.ETag);
        domain.CommitReservation(current.Quantity);
        var reservationDomain = ToDomain(current);
        reservationDomain.Commit();
        var batch = _inventoryContainer.CreateTransactionalBatch(new PartitionKey(reservation.FranchiseId))
            .ReplaceItem(inventory.Id, ToInventoryDocument(domain, inventory.ETag), new TransactionalBatchItemRequestOptions { IfMatchEtag = inventory.ETag })
            .ReplaceItem(current.Id, ToReservationDocument(reservationDomain), new TransactionalBatchItemRequestOptions { IfMatchEtag = current.ETag });
        using var response = await batch.ExecuteAsync(cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.PreconditionFailed)
            throw new StaleWriteException("Inventory changed concurrently while committing the reservation.");
        ThrowBatchFailure(response, "commit inventory reservation");
        reservation.Commit();
        await WriteAuditOnceAsync(reservation, "Commit", cancellationToken);
    }

    /// <inheritdoc />
    public async Task RestoreCommittedAsync(InventoryReservation reservation, CancellationToken cancellationToken = default)
    {
        var current = await ReadReservationDocumentAsync(reservation.FranchiseId, reservation.Id, cancellationToken);
        if (current.Status == InventoryReservationStatus.Restocked)
        {
            if (current.RestockPreviousQuantity.HasValue && current.RestockNewQuantity.HasValue)
                await WriteCancellationInventoryAuditOnceAsync(current, cancellationToken);
            else
                await WriteAuditOnceAsync(reservation, "Restock", cancellationToken);
            return;
        }
        if (current.Status != InventoryReservationStatus.Committed)
            throw new InvalidOperationException("Only committed reservations can have physical stock restored.");

        var inventory = await ReadInventoryAsync(reservation.FranchiseId, reservation.ProductId, reservation.VariantId, cancellationToken)
            ?? throw new InvalidOperationException("Cannot restore committed stock without inventory state.");
        var domain = new InventoryItem(inventory.Id, inventory.FranchiseId, inventory.ProductId, inventory.VariantId, inventory.OnHandQuantity, inventory.ReservedQuantity, inventory.EditionSize, inventory.TotalProducedQuantity, inventory.ETag);
        domain.RestoreCommittedStock(current.Quantity);
        var reservationDomain = ToDomain(current);
        reservationDomain.MarkRestocked();
        var reservationDocument = ToReservationDocument(reservationDomain);
        reservationDocument.RestockPreviousQuantity = inventory.OnHandQuantity;
        reservationDocument.RestockNewQuantity = domain.OnHandQuantity;
        var batch = _inventoryContainer.CreateTransactionalBatch(new PartitionKey(reservation.FranchiseId))
            .ReplaceItem(inventory.Id, ToInventoryDocument(domain, inventory.ETag), new TransactionalBatchItemRequestOptions { IfMatchEtag = inventory.ETag })
            .ReplaceItem(current.Id, reservationDocument, new TransactionalBatchItemRequestOptions { IfMatchEtag = current.ETag });
        using var response = await batch.ExecuteAsync(cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.PreconditionFailed)
            throw new StaleWriteException("Inventory changed concurrently while restoring cancelled-order stock.");
        ThrowBatchFailure(response, "restore cancelled-order inventory");
        current.RestockPreviousQuantity = inventory.OnHandQuantity;
        current.RestockNewQuantity = domain.OnHandQuantity;
        reservation.MarkRestocked();
        await WriteCancellationInventoryAuditOnceAsync(current, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<InventoryReservation?> GetByIdAsync(string franchiseId, string reservationId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _inventoryContainer.ReadItemAsync<ReservationDocument>(reservationId, new PartitionKey(franchiseId), cancellationToken: cancellationToken);
            return ToDomain(response.Resource);
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound) { return null; }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<InventoryReservation>> GetByOrderIdAsync(string orderId, CancellationToken cancellationToken = default)
    {
        var query = _inventoryContainer.GetItemLinqQueryable<ReservationDocument>()
            .Where(item => item.DocumentType == "InventoryReservation" && item.OrderId == orderId)
            .ToFeedIterator();
        var result = new List<InventoryReservation>();
        while (query.HasMoreResults)
        {
            var page = await query.ReadNextAsync(cancellationToken);
            result.AddRange(page.Select(ToDomain));
        }
        return result;
    }

    private async Task<ReservationDocument> ReadReservationDocumentAsync(string franchiseId, string reservationId, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _inventoryContainer.ReadItemAsync<ReservationDocument>(
                reservationId,
                new PartitionKey(franchiseId),
                cancellationToken: cancellationToken);
            response.Resource.ETag = response.ETag;
            return response.Resource;
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException("The inventory reservation was not found.", exception);
        }
    }

    private async Task WriteAuditOnceAsync(InventoryReservation reservation, string operation, CancellationToken cancellationToken)
    {
        var audit = new ReservationAuditDocument
        {
            Id = $"{reservation.Id}-{operation.ToLowerInvariant()}",
            FranchiseId = reservation.FranchiseId,
            ProductId = reservation.ProductId,
            VariantId = reservation.VariantId,
            Quantity = reservation.Quantity,
            Operation = operation,
            ReferenceId = reservation.OrderId,
            ChangedAtUtc = DateTime.UtcNow
        };
        try
        {
            await _auditContainer.CreateItemAsync(audit, new PartitionKey(reservation.FranchiseId), cancellationToken: cancellationToken);
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
        }
    }

    private async Task WriteCancellationInventoryAuditOnceAsync(ReservationDocument reservation, CancellationToken cancellationToken)
    {
        var audit = new CancellationInventoryAuditDocument
        {
            Id = $"{reservation.Id}-order-cancellation",
            FranchiseId = reservation.FranchiseId,
            ProductId = reservation.ProductId,
            VariantId = reservation.VariantId,
            PreviousQuantity = reservation.RestockPreviousQuantity!.Value,
            NewQuantity = reservation.RestockNewQuantity!.Value,
            ChangeReason = InventoryChangeReason.OrderCancellation,
            Remarks = "Committed stock restored after order cancellation.",
            ReferenceId = reservation.OrderId,
            ChangedBy = "system",
            ChangedAtUtc = DateTime.UtcNow
        };
        try
        {
            await _auditContainer.CreateItemAsync(
                audit,
                new PartitionKey(reservation.FranchiseId),
                cancellationToken: cancellationToken);
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
        }
    }

    private static void ThrowBatchFailure(TransactionalBatchResponse response, string operation)
    {
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Cosmos DB could not {operation}; status code: {(int)response.StatusCode} ({response.StatusCode}).");
    }

    private static string CreateReservationId(string franchiseId, string productId, string orderId, string variantId)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{franchiseId}|{productId}|{orderId}|{variantId}"));
        return new Guid(hash.AsSpan(0, 16)).ToString("D");
    }

    private async Task<InventoryReadDocument?> ReadInventoryAsync(string franchiseId, string productId, string variantId, CancellationToken cancellationToken)
    {
        var query = _inventoryContainer.GetItemLinqQueryable<InventoryReadDocument>(requestOptions: new QueryRequestOptions { PartitionKey = new PartitionKey(franchiseId) })
            .Where(item => item.DocumentType == "InventoryItem" && item.ProductId == productId && item.VariantId == variantId).Take(1).ToFeedIterator();
        while (query.HasMoreResults)
        {
            var page = await query.ReadNextAsync(cancellationToken);
            var document = page.FirstOrDefault();
            if (document is not null) return document;
        }
        return null;
    }

    private static InventoryDocument ToInventoryDocument(InventoryItem item, string? etag) => new() { Id = item.Id, DocumentType = "InventoryItem", FranchiseId = item.FranchiseId, ProductId = item.ProductId, VariantId = item.VariantId, OnHandQuantity = item.OnHandQuantity, ReservedQuantity = item.ReservedQuantity, EditionSize = item.EditionSize, TotalProducedQuantity = item.TotalProducedQuantity, UpdatedAtUtc = item.UpdatedAtUtc };
    private static ReservationDocument ToReservationDocument(InventoryReservation reservation) => new() { Id = reservation.Id, DocumentType = "InventoryReservation", FranchiseId = reservation.FranchiseId, ProductId = reservation.ProductId, OrderId = reservation.OrderId, VariantId = reservation.VariantId, Quantity = reservation.Quantity, Status = reservation.Status, CreatedAtUtc = reservation.CreatedAtUtc, UpdatedAtUtc = reservation.UpdatedAtUtc, ExpiresAtUtc = reservation.ExpiresAtUtc };
    private static InventoryReservation ToDomain(ReservationDocument document) => InventoryReservation.Restore(document.Id, document.FranchiseId, document.ProductId, document.OrderId, document.VariantId, document.Quantity, document.Status, document.CreatedAtUtc, document.UpdatedAtUtc, document.ExpiresAtUtc);

    private sealed class InventoryReadDocument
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
        [JsonProperty("_etag")]
        public string? ETag { get; set; }
        public int SellableQuantity => OnHandQuantity - ReservedQuantity;
    }

    private sealed class InventoryDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;
        [JsonProperty("documentType")]
        public string DocumentType { get; set; } = "InventoryItem";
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
        [JsonProperty("updatedAtUtc")]
        public DateTime UpdatedAtUtc { get; set; }
    }

    private sealed class ReservationDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;
        [JsonProperty("documentType")]
        public string DocumentType { get; set; } = string.Empty;
        [JsonProperty("franchiseId")]
        public string FranchiseId { get; set; } = string.Empty;
        [JsonProperty("productId")]
        public string ProductId { get; set; } = string.Empty;
        [JsonProperty("orderId")]
        public string OrderId { get; set; } = string.Empty;
        [JsonProperty("variantId")]
        public string VariantId { get; set; } = string.Empty;
        [JsonProperty("quantity")]
        public int Quantity { get; set; }
        [JsonProperty("status")]
        public InventoryReservationStatus Status { get; set; }
        [JsonProperty("createdAtUtc")]
        public DateTime CreatedAtUtc { get; set; }
        [JsonProperty("updatedAtUtc")]
        public DateTime UpdatedAtUtc { get; set; }
        [JsonProperty("expiresAtUtc")]
        public DateTime? ExpiresAtUtc { get; set; }
        [JsonProperty("restockPreviousQuantity")]
        public int? RestockPreviousQuantity { get; set; }
        [JsonProperty("restockNewQuantity")]
        public int? RestockNewQuantity { get; set; }
        [JsonProperty("_etag", NullValueHandling = NullValueHandling.Ignore)]
        public string? ETag { get; set; }
    }

    private sealed class CancellationInventoryAuditDocument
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
        public InventoryChangeReason ChangeReason { get; set; }
        [JsonProperty("remarks")]
        public string Remarks { get; set; } = string.Empty;
        [JsonProperty("referenceId")]
        public string ReferenceId { get; set; } = string.Empty;
        [JsonProperty("changedBy")]
        public string ChangedBy { get; set; } = string.Empty;
        [JsonProperty("changedAtUtc")]
        public DateTime ChangedAtUtc { get; set; }
    }

    private sealed class ReservationAuditDocument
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
        [JsonProperty("operation")]
        public string Operation { get; set; } = string.Empty;
        [JsonProperty("referenceId")]
        public string? ReferenceId { get; set; }
        [JsonProperty("changedAtUtc")]
        public DateTime ChangedAtUtc { get; set; }
    }
}
