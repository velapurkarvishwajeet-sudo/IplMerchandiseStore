namespace IplMerchandise.Domain.ValueObjects;

/// <summary>Validates and normalizes Indian mobile numbers to ten digits.</summary>
public static class IndianMobileNumber
{
    /// <summary>Returns a ten-digit Indian mobile number or null when the input is invalid.</summary>
    public static string? TryNormalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var input = value.Trim();
        var digits = new System.Text.StringBuilder(input.Length);
        for (var index = 0; index < input.Length; index++)
        {
            var character = input[index];
            if (character is >= '0' and <= '9')
            {
                digits.Append(character);
            }
            else if (character == '+')
            {
                if (index != 0)
                    return null;
            }
            else if (character is not (' ' or '-' or '(' or ')' or '.'))
            {
                return null;
            }
        }

        var normalized = digits.ToString();
        if (input.StartsWith('+') && !normalized.StartsWith("91", StringComparison.Ordinal))
            return null;
        if (normalized.Length == 12 && normalized.StartsWith("91", StringComparison.Ordinal))
            normalized = normalized[2..];

        return normalized.Length == 10 && normalized[0] is >= '6' and <= '9'
            ? normalized
            : null;
    }

    /// <summary>Normalizes an Indian mobile number or throws when it is invalid.</summary>
    public static string Normalize(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return TryNormalize(value)
            ?? throw new ArgumentException("A valid Indian mobile number is required.", nameof(value));
    }
}
