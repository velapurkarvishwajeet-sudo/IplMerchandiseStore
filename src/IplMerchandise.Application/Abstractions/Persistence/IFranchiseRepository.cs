using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>
/// Defines persistence operations for IPL franchises.
/// </summary>
public interface IFranchiseRepository
{
    /// <summary>
    /// Checks whether a franchise with the specified code already exists.
    /// </summary>
    Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a franchise by its identifier.
    /// </summary>
    Task<Franchise?> GetByIdAsync(
        string franchiseId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new franchise to the persistence store.
    /// </summary>
    Task AddAsync(
        Franchise franchise,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing franchise.
    /// </summary>
    Task<bool> UpdateAsync(
        Franchise franchise,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves franchises, optionally filtering to active franchises only.
    /// </summary>
    Task<IReadOnlyList<Franchise>> GetAllAsync(
        bool activeOnly = false,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves a filtered page for the administrative franchise table.</summary>
    Task<CursorListingPage<Franchise>> GetAdminPageAsync(
        int pageSize,
        string? continuationToken,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This repository does not support paged franchise listing.");
}
