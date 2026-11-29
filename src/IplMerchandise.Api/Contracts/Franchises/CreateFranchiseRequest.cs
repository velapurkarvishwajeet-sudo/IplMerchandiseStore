using System.ComponentModel.DataAnnotations;

namespace IplMerchandise.Api.Contracts.Franchises;

/// <summary>
/// Represents the request to create an IPL franchise.
/// </summary>
public sealed class CreateFranchiseRequest
{
    /// <summary>
    /// Gets or sets the franchise display name.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the unique franchise code.
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Code { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional franchise description.
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; init; }

    /// <summary>
    /// Gets or sets the optional franchise logo URL.
    /// </summary>
    [Url]
    [MaxLength(500)]
    public string? LogoUrl { get; init; }

    /// <summary>
    /// Gets or sets whether the franchise is active.
    /// </summary>
    public bool IsActive { get; init; } = true;
}
