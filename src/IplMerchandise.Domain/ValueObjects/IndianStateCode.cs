namespace IplMerchandise.Domain.ValueObjects;

/// <summary>Validates Indian state and union-territory codes and resolves legacy aliases.</summary>
public static class IndianStateCode
{
    private static readonly HashSet<string> CanonicalCodes = new(StringComparer.Ordinal)
    {
        "AP", "AR", "AS", "BR", "CG", "GA", "GJ", "HR", "HP", "JH", "KA", "KL",
        "MP", "MH", "MN", "ML", "MZ", "NL", "OD", "PB", "RJ", "SK", "TN", "TS",
        "TR", "UP", "UK", "WB", "AN", "CH", "DD", "DL", "JK", "LA", "LD", "PY"
    };

    /// <summary>Returns the canonical state or union-territory code, or null when invalid.</summary>
    public static string? TryNormalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var code = value.Trim().ToUpperInvariant();
        code = code switch
        {
            "CT" => "CG",
            "OR" => "OD",
            "UT" => "UK",
            "DH" => "DD",
            _ => code
        };

        return CanonicalCodes.Contains(code) ? code : null;
    }

    /// <summary>Returns the canonical state or union-territory code or throws when invalid.</summary>
    public static string Normalize(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return TryNormalize(value)
            ?? throw new ArgumentException("A valid Indian state or union territory code is required.", nameof(value));
    }
}
