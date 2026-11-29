using System.ComponentModel.DataAnnotations;

namespace IplMerchandise.Api.Contracts.Franchises;

/// <summary>
/// Represents the request to update an IPL franchise.
/// </summary>
public sealed record UpdateFranchiseRequest
{
    /// <summary>
    /// Gets the franchise display name.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Gets the unique franchise code.
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Code { get; init; } = string.Empty;

    /// <summary>
    /// Gets the optional franchise description.
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; init; }

    /// <summary>
    /// Gets the optional franchise logo URL.
    /// </summary>
    [Url]
    [MaxLength(500)]
    public string? LogoUrl { get; init; }

    /// <summary>
    /// Gets whether the franchise is active.
    /// </summary>
    public bool IsActive { get; init; } = true;
}
