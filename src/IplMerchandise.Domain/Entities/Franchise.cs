namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents an IPL franchise in the merchandise store.
/// </summary>
public sealed class Franchise
{
    /// <summary>
    /// Gets the unique franchise identifier.
    /// </summary>
    public string Id { get; private set; }

    /// <summary>
    /// Gets the display name of the franchise.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the unique franchise code.
    /// </summary>
    public string Code { get; private set; }

    /// <summary>
    /// Gets the optional franchise description.
    /// </summary>
    public string? Description { get; private set; }

    /// <summary>
    /// Gets the optional franchise logo URL.
    /// </summary>
    public string? LogoUrl { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the franchise is active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Initializes a new instance of the Franchise entity.
    /// </summary>
    public Franchise(
        string id,
        string name,
        string code,
        string? description,
        string? logoUrl,
        bool isActive)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Franchise ID is required.", nameof(id));

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Franchise name is required.", nameof(name));

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Franchise code is required.", nameof(code));

        Id = id.Trim();
        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();

        Description = string.IsNullOrWhiteSpace(description)
            ? null
            : description.Trim();

        LogoUrl = string.IsNullOrWhiteSpace(logoUrl)
            ? null
            : logoUrl.Trim();

        IsActive = isActive;
    }

    /// <summary>
    /// Activates the franchise.
    /// </summary>
    public void Activate()
    {
        IsActive = true;
    }

    /// <summary>
    /// Deactivates the franchise.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
    }

    /// <summary>
    /// Updates the franchise's editable details and active status.
    /// </summary>
    public void UpdateDetails(
        string name,
        string code,
        string? description,
        string? logoUrl,
        bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Franchise name is required.", nameof(name));

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Franchise code is required.", nameof(code));

        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        Description = string.IsNullOrWhiteSpace(description)
            ? null
            : description.Trim();
        LogoUrl = string.IsNullOrWhiteSpace(logoUrl)
            ? null
            : logoUrl.Trim();

        if (isActive)
            Activate();
        else
            Deactivate();
    }
}
