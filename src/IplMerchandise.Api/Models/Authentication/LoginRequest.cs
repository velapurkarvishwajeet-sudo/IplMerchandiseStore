using System.ComponentModel.DataAnnotations;

namespace IplMerchandise.Api.Models.Authentication;

/// <summary>
/// Represents a user login request.
/// </summary>
public sealed class LoginRequest
{
    /// <summary>
    /// Gets or sets the user's email address.
    /// </summary>
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the user's password.
    /// </summary>
    [Required]
    public string Password { get; set; } = string.Empty;
}
