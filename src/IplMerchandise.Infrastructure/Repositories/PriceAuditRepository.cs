using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;
using Microsoft.Azure.Cosmos;
using Newtonsoft.Json;

namespace IplMerchandise.Infrastructure.Repositories;

/// <summary>Provides Cosmos persistence for immutable price audit records.</summary>
public sealed class PriceAuditRepository : IPriceAuditRepository
{
    private readonly Container _container;

    /// <summary>Initializes the price audit repository.</summary>
    public PriceAuditRepository(CosmosClient client, string databaseName)
    {
        _container = client.GetDatabase(databaseName).GetContainer("PriceAudits");
    }

    /// <inheritdoc />
    public async Task AddAsync(PriceAudit audit, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(audit);
        await _container.CreateItemAsync(ToDocument(audit), new PartitionKey(audit.FranchiseId), cancellationToken: cancellationToken);
    }

    private static PriceAuditDocument ToDocument(PriceAudit audit) => new()
    {
        Id = audit.Id,
        FranchiseId = audit.FranchiseId,
        ProductId = audit.ProductId,
        VariantId = audit.VariantId,
        PreviousPrice = audit.PreviousPrice,
        NewPrice = audit.NewPrice,
        ChangeReason = audit.ChangeReason,
        ChangedBy = audit.ChangedBy,
        ChangedAtUtc = audit.ChangedAtUtc
    };

    private sealed class PriceAuditDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;
        [JsonProperty("franchiseId")]
        public string FranchiseId { get; set; } = string.Empty;
        [JsonProperty("productId")]
        public string ProductId { get; set; } = string.Empty;
        [JsonProperty("variantId")]
        public string? VariantId { get; set; }
        [JsonProperty("previousPrice")]
        public decimal PreviousPrice { get; set; }
        [JsonProperty("newPrice")]
        public decimal NewPrice { get; set; }
        [JsonProperty("changeReason")]
        public PriceChangeReason ChangeReason { get; set; }
        [JsonProperty("changedBy")]
        public string? ChangedBy { get; set; }
        [JsonProperty("changedAtUtc")]
        public DateTime ChangedAtUtc { get; set; }
    }
}
