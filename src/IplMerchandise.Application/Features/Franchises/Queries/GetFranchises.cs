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
}
