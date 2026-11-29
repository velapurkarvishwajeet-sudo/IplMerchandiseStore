namespace IplMerchandise.Domain.Enums;

/// <summary>Defines the product types supported by the merchandise catalogue.</summary>
public static class MerchandiseProductTypes
{
    public static IReadOnlyList<string> Allowed { get; } = Array.AsReadOnly(
    [
        "Jersey",
        "Cap",
        "Flag",
        "Signed Photograph",
        "Other"
    ]);

    public static bool IsAllowed(string? value) =>
        value is not null && Allowed.Contains(value.Trim(), StringComparer.OrdinalIgnoreCase);
}
