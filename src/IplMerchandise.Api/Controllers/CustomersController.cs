using System.Security.Claims;
using IplMerchandise.Api.Contracts.Customers;
using IplMerchandise.Application.Features.Customers.Commands;
using IplMerchandise.Application.Features.Customers.Commands.SetDefaultCustomerAddress;
using IplMerchandise.Application.Features.Customers.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IplMerchandise.Api.Controllers;

/// <summary>
/// Provides customer profile and address management endpoints.
/// </summary>
/// <remarks>
/// Initializes the customers controller.
/// </remarks>
[ApiController]
[Route("api/customers")]
[Route("api/v1/customers")]
[Authorize(Roles = "Customer")]
public sealed class CustomersController(
    GetCustomerByIdentityUserIdQueryHandler getCustomerHandler,
    UpdateCustomerProfileCommandHandler updateProfileHandler,
    AddCustomerAddressCommandHandler addAddressHandler,
    UpdateCustomerAddressCommandHandler updateAddressHandler,
    SetDefaultCustomerAddressCommandHandler setDefaultAddressHandler,
    RemoveCustomerAddressCommandHandler removeAddressHandler,
    ILogger<CustomersController> logger) : ControllerBase
{
    private readonly GetCustomerByIdentityUserIdQueryHandler _getCustomerHandler = getCustomerHandler;
    private readonly UpdateCustomerProfileCommandHandler _updateProfileHandler = updateProfileHandler;
    private readonly AddCustomerAddressCommandHandler _addAddressHandler = addAddressHandler;
    private readonly UpdateCustomerAddressCommandHandler _updateAddressHandler = updateAddressHandler;
    private readonly SetDefaultCustomerAddressCommandHandler _setDefaultAddressHandler = setDefaultAddressHandler;
    private readonly RemoveCustomerAddressCommandHandler _removeAddressHandler = removeAddressHandler;

    /// <summary>
    /// Gets the authenticated customer's profile.
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyProfile(
        CancellationToken cancellationToken)
    {
        var customer = await _getCustomerHandler.Handle(
            new GetCustomerByIdentityUserIdQuery(GetIdentityUserId()),
            cancellationToken);

        if (customer is null)
        {
            return NotFound(new ProblemDetails { Title = "Customer profile not found", Status = StatusCodes.Status404NotFound });
        }

        return Ok(MapResponse(customer));
    }

    /// <summary>
    /// Updates the authenticated customer's profile.
    /// </summary>
    [HttpPut("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMyProfile(
        UpdateCustomerProfileRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _updateProfileHandler.Handle(
                new UpdateCustomerProfileCommand(
                    GetIdentityUserId(),
                    request.FullName,
                    request.PhoneNumber),
                cancellationToken);

            logger.LogInformation("Customer profile mutation completed. Operation: {Operation}", "UpdateProfile");
            return Ok(new { message = "Customer profile updated successfully." });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new ProblemDetails { Title = "Customer profile not found", Detail = exception.Message, Status = StatusCodes.Status404NotFound });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid customer profile", Detail = exception.Message, Status = StatusCodes.Status400BadRequest });
        }
    }

    /// <summary>
    /// Adds an address to the authenticated customer's profile.
    /// </summary>
    [HttpPost("me/addresses")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddAddress(
        AddCustomerAddressRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var addressId = await _addAddressHandler.Handle(
                new AddCustomerAddressCommand(
                    GetIdentityUserId(),
                    request.AddressLine1,
                    request.AddressLine2,
                    request.City,
                    request.StateCode,
                    request.PostalCode,
                    request.IsDefault),
                cancellationToken);

            logger.LogInformation("Customer address mutation completed. Operation: {Operation}", "AddAddress");
            return Ok(new { addressId });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new ProblemDetails { Title = "Customer profile not found", Detail = exception.Message, Status = StatusCodes.Status404NotFound });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid customer address", Detail = exception.Message, Status = StatusCodes.Status400BadRequest });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails { Title = "Customer address conflict", Detail = exception.Message, Status = StatusCodes.Status409Conflict });
        }
    }

    /// <summary>
    /// Updates an address belonging to the authenticated customer.
    /// </summary>
    [HttpPut("me/addresses/{addressId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAddress(
        string addressId,
        UpdateCustomerAddressRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _updateAddressHandler.Handle(
                new UpdateCustomerAddressCommand(
                    GetIdentityUserId(),
                    addressId,
                    request.AddressLine1,
                    request.AddressLine2,
                    request.City,
                    request.StateCode,
                    request.PostalCode),
                cancellationToken);

            logger.LogInformation("Customer address mutation completed. Operation: {Operation}", "UpdateAddress");
            return Ok(new { message = "Customer address updated successfully." });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new ProblemDetails { Title = "Customer address not found", Detail = exception.Message, Status = StatusCodes.Status404NotFound });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid customer address", Detail = exception.Message, Status = StatusCodes.Status400BadRequest });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails { Title = "Customer address conflict", Detail = exception.Message, Status = StatusCodes.Status409Conflict });
        }
    }

    /// <summary>
    /// Sets an address as the authenticated customer's default address.
    /// </summary>
    [HttpPut("me/addresses/{addressId}/default")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetDefaultAddress(
        string addressId,
        CancellationToken cancellationToken)
    {
        try
        {
            await _setDefaultAddressHandler.Handle(
                new SetDefaultCustomerAddressCommand(
                    GetIdentityUserId(),
                    addressId),
                cancellationToken);

            logger.LogInformation("Customer address mutation completed. Operation: {Operation}", "SetDefaultAddress");
            return Ok(new { message = "Default address updated successfully." });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new ProblemDetails { Title = "Customer address not found", Detail = exception.Message, Status = StatusCodes.Status404NotFound });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails { Title = "Customer address conflict", Detail = exception.Message, Status = StatusCodes.Status409Conflict });
        }
    }

    /// <summary>
    /// Removes an address belonging to the authenticated customer.
    /// </summary>
    [HttpDelete("me/addresses/{addressId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveAddress(
        string addressId,
        CancellationToken cancellationToken)
    {
        try
        {
            await _removeAddressHandler.Handle(
                new RemoveCustomerAddressCommand(
                    GetIdentityUserId(),
                    addressId),
                cancellationToken);

            logger.LogInformation("Customer address mutation completed. Operation: {Operation}", "RemoveAddress");
            return Ok(new { message = "Customer address removed successfully." });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new ProblemDetails { Title = "Customer address not found", Detail = exception.Message, Status = StatusCodes.Status404NotFound });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails { Title = "Customer address conflict", Detail = exception.Message, Status = StatusCodes.Status409Conflict });
        }
    }

    private string GetIdentityUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? throw new InvalidOperationException(
                "The authenticated user identifier claim is missing.");
    }

    private static CustomerResponse MapResponse(
        Domain.Entities.Customer customer)
    {
        return new CustomerResponse(
            customer.Id,
            customer.FullName,
            customer.PhoneNumber,
            customer.IsActive,
            customer.CreatedAtUtc,
            [.. customer.Addresses
                .Select(address => new CustomerAddressResponse(
                    address.Id,
                    address.AddressLine1,
                    address.AddressLine2,
                    address.City,
                    address.StateCode,
                    address.PostalCode,
                    address.IsDefault))]);
    }
}
