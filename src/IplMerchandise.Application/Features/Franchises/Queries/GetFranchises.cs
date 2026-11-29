using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Features.Franchises.Queries;

/// <summary>
/// Represents a request to retrieve IPL franchises.
/// </summary>
public sealed record GetFranchisesQuery(bool ActiveOnly = false);

/// <summary>
/// Handles requests to retrieve IPL franchises.
/// </summary>
public sealed class GetFranchisesQueryHandler(
    IFranchiseRepository franchiseRepository)
{
    private readonly IFranchiseRepository _franchiseRepository = franchiseRepository;

    /// <summary>
    /// Retrieves franchises matching the specified query.
    /// </summary>
    public Task<IReadOnlyList<Franchise>> Handle(GetFranchisesQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        return _franchiseRepository.GetAllAsync(
            query.ActiveOnly,
            cancellationToken);
    }

    /// <summary>Retrieves a filtered administrative page of franchises.</summary>
    public Task<CursorListingPage<Franchise>> HandleAdminPage(
        int pageSize,
        string? continuationToken,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        if (pageSize is < 1 or > 50)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 50.");
        if (continuationToken?.Length > 8192)
            throw new ArgumentException("The continuation token exceeds the supported length.", nameof(continuationToken));
        if (search?.Length > 100)
            throw new ArgumentException("Search cannot exceed 100 characters.", nameof(search));

        return _franchiseRepository.GetAdminPageAsync(
            pageSize,
            continuationToken,
            search,
            isActive,
            cancellationToken);
    }
}
