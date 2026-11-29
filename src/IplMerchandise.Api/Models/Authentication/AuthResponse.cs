namespace IplMerchandise.Api.Models.Authentication;

/// <summary>
/// Represents a successful authentication response.
/// </summary>
public sealed record AuthResponse(
    string UserId,
    string? CustomerId,
    string Email,
    IReadOnlyList<string> Roles,
    string AccessToken,
    DateTime ExpiresAtUtc);
