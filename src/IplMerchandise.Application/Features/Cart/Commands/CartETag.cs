namespace IplMerchandise.Application.Features.Cart.Commands;

internal static class CartETag
{
    public static bool Matches(string? currentETag, string? expectedETag) =>
        !string.IsNullOrWhiteSpace(currentETag) &&
        !string.IsNullOrWhiteSpace(expectedETag) &&
        string.Equals(
            Normalize(currentETag),
            Normalize(expectedETag),
            StringComparison.Ordinal);

    private static string Normalize(string etag) => etag.Trim().Trim('"');
}
