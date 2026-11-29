namespace IplMerchandise.Api.Contracts.Common;

/// <summary>Represents a page of API results and the cursor for the next page.</summary>
public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    string? ContinuationToken);
