using IplMerchandise.Api.Models.Authentication;
using IplMerchandise.Application.Features.Customers.Commands;
using IplMerchandise.Application.Features.Customers.Queries;
using IplMerchandise.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace IplMerchandise.Api.Controllers;

/// <summary>
/// Provides customer registration and authentication endpoints.
/// </summary>
/// <remarks>
/// Initializes the authentication controller.
/// </remarks>
[ApiController]
[Route("api/auth")]
[Route("api/v1/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    RoleManager<IdentityRole> roleManager,
    CreateCustomerCommandHandler createCustomerHandler,
    JwtTokenService jwtTokenService,
    IOptions<JwtSettings> jwtSettings,
    GetCustomerByIdentityUserIdQueryHandler getCustomerHandler,
    ILogger<AuthController> logger) : ControllerBase
{
    private const string CustomerRole = "Customer";

    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly RoleManager<IdentityRole> _roleManager = roleManager;
    private readonly CreateCustomerCommandHandler _createCustomerHandler = createCustomerHandler;
    private readonly JwtTokenService _jwtTokenService = jwtTokenService;
    private readonly JwtSettings _jwtSettings = jwtSettings.Value;
    private readonly GetCustomerByIdentityUserIdQueryHandler _getCustomerHandler = getCustomerHandler;
    private readonly ILogger<AuthController> _logger = logger;

    /// <summary>
    /// Registers a new customer account.
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var existingUser = await _userManager.FindByEmailAsync(request.Email);

        if (existingUser is not null)
        {
            _logger.LogWarning("Customer registration was rejected because the account already exists.");
            return Conflict(new ProblemDetails
            {
                Title = "Account already exists",
                Detail = "An account with this email already exists.",
                Status = StatusCodes.Status409Conflict
            });
        }

        var user = new ApplicationUser
        {
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            PhoneNumber = request.PhoneNumber
        };

        var createResult = await _userManager.CreateAsync(
            user,
            request.Password);

        if (!createResult.Succeeded)
        {
            _logger.LogInformation(
                "Customer registration was rejected by identity validation. ErrorCount: {ErrorCount}",
                createResult.Errors.Count());
            var errors = createResult.Errors
                .GroupBy(error => error.Code)
                .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray());
            return BadRequest(new ValidationProblemDetails(errors));
        }

        try
        {
            if (!await _roleManager.RoleExistsAsync(CustomerRole))
            {
                var roleResult = await _roleManager.CreateAsync(
                    new IdentityRole(CustomerRole));

                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Unable to create the Customer role: " +
                        string.Join(", ", roleResult.Errors.Select(
                            error => error.Description)));
                }
            }

            var roleAssignment = await _userManager.AddToRoleAsync(
                user,
                CustomerRole);

            if (!roleAssignment.Succeeded)
            {
                throw new InvalidOperationException(
                    "Unable to assign the Customer role: " +
                    string.Join(", ", roleAssignment.Errors.Select(
                        error => error.Description)));
            }

            var customerId = await _createCustomerHandler.Handle(
                new CreateCustomerCommand(
                    user.Id,
                    request.FullName,
                    request.PhoneNumber),
                cancellationToken);

            var token = await _jwtTokenService.GenerateTokenAsync(user);

            var response = new AuthResponse(
                user.Id,
                customerId,
                user.Email!,
                [CustomerRole],
                token,
                DateTime.UtcNow.AddMinutes(
                    _jwtSettings.ExpirationInMinutes));

            _logger.LogInformation("Customer registration completed successfully.");
            return StatusCode(StatusCodes.Status201Created, response);
        }
        catch (Exception registrationException)
        {
            try
            {
                var cleanupResult = await _userManager.DeleteAsync(user);
                if (!cleanupResult.Succeeded)
                {
                    _logger.LogError(
                        "Registration compensation failed. RegistrationFailureType: {RegistrationFailureType}; IdentityErrorCount: {IdentityErrorCount}",
                        registrationException.GetType().FullName,
                        cleanupResult.Errors.Count());
                }
            }
            catch (Exception cleanupException)
            {
                _logger.LogError(
                    "Registration compensation threw an exception. RegistrationFailureType: {RegistrationFailureType}; CleanupFailureType: {CleanupFailureType}",
                    registrationException.GetType().FullName,
                    cleanupException.GetType().FullName);
            }

            throw;
        }
    }

    /// <summary>
    /// Authenticates a user and returns an access token.
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);

        if (user is null)
        {
            _logger.LogWarning("Authentication attempt was rejected.");
            return Unauthorized(new ProblemDetails
            {
                Title = "Authentication failed",
                Detail = "Invalid email or password.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var signInResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (!signInResult.Succeeded)
        {
            _logger.LogWarning("Authentication attempt was rejected.");
            return Unauthorized(new ProblemDetails
            {
                Title = "Authentication failed",
                Detail = "Invalid email or password.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var roles = await _userManager.GetRolesAsync(user);
        var token = await _jwtTokenService.GenerateTokenAsync(user);

        var customer = roles.Contains(CustomerRole)
            ? await GetCustomerIdAsync(user.Id)
            : null;

        var response = new AuthResponse(
            user.Id,
            customer,
            user.Email!,
            [.. roles],
            token,
            DateTime.UtcNow.AddMinutes(
                _jwtSettings.ExpirationInMinutes));

        _logger.LogInformation("Authentication completed successfully.");
        return Ok(response);
    }

    private async Task<string?> GetCustomerIdAsync(string identityUserId)
    {
        var customer = await _getCustomerHandler.Handle(
            new GetCustomerByIdentityUserIdQuery(identityUserId));

        return customer?.Id;
    }
}
