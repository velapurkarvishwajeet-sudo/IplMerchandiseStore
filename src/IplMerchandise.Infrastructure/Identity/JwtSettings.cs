namespace IplMerchandise.Infrastructure.Identity;

/// <summary>
/// Defines JWT authentication configuration.
/// </summary>
public sealed class JwtSettings
{
    /// <summary>
    /// Gets or sets the token issuer.
    /// </summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the token audience.
    /// </summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the signing key.
    /// </summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets token expiration in minutes.
    /// </summary>
    public int ExpirationInMinutes { get; set; } = 60;
}
