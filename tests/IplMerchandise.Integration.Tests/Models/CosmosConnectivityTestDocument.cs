using Newtonsoft.Json;

namespace IplMerchandise.Integration.Tests.Models;

public class CosmosConnectivityTestDocument
{
    [JsonProperty("id")]
    public required string Id { get; init; }

    [JsonProperty("franchiseId")]
    public required string FranchiseId { get; init; }

    [JsonProperty("name")]
    public required string Name { get; init; }

    [JsonProperty("createdAtUtc")]
    public DateTime CreatedAtUtc { get; init; }
}
