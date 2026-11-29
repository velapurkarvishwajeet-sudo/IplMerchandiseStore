namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>Represents one page of records and its continuation token.</summary>
public sealed record CursorListingPage<T>(
    IReadOnlyList<T> Items,
    string? ContinuationToken);
