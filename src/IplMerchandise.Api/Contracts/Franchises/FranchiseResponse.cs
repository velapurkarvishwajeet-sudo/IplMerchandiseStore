namespace IplMerchandise.Api.Contracts.Franchises;

/// <summary>
/// Represents an IPL franchise API response.
/// </summary>
public sealed record FranchiseResponse(string Id, string Name, string Code, string? Description, string? LogoUrl, bool IsActive);
