using System.ComponentModel.DataAnnotations;
using IplMerchandise.Api.Contracts.Validation;

namespace IplMerchandise.Api.Models.Authentication;

/// <summary>
/// Represents a customer registration request.
/// </summary>
public sealed class RegisterRequest
{
    /// <summary>
    /// Gets or sets the customer's full name.
    /// </summary>
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the customer's email address.
    /// </summary>
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the customer's password.
    /// </summary>
    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the customer's phone number.
    /// </summary>
    [IndianMobileNumber]
    [StringLength(20)]
    public string? PhoneNumber { get; set; }
}
