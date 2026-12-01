using IplMerchandise.Api.Contracts.Common;
using IplMerchandise.Api.Contracts.ShippingRates;
using IplMerchandise.Application.Features.ShippingRates.Commands;
using IplMerchandise.Application.Features.ShippingRates.Queries;
using IplMerchandise.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IplMerchandise.Api.Controllers;

/// <summary>Provides shipping rate retrieval and administration endpoints.</summary>
/// <remarks>Initializes the shipping rates controller.</remarks>
[ApiController]
[Route("api/shipping-rates")]
[Route("api/v1/shipping-rates")]
public sealed class ShippingRatesController(GetShippingRateQueryHandler getHandler, ListShippingRatesQueryHandler listHandler, CreateShippingRateCommandHandler createHandler, UpdateShippingRateCommandHandler updateHandler, DeactivateShippingRateCommandHandler deactivateHandler, ILogger<ShippingRatesController> logger) : ControllerBase
{
    private readonly GetShippingRateQueryHandler _getHandler = getHandler;
    private readonly ListShippingRatesQueryHandler _listHandler = listHandler;
    private readonly CreateShippingRateCommandHandler _createHandler = createHandler;
    private readonly UpdateShippingRateCommandHandler _updateHandler = updateHandler;
    private readonly DeactivateShippingRateCommandHandler _deactivateHandler = deactivateHandler;

    /// <summary>Lists active or all shipping rates.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ShippingRateResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ShippingRateResponse>>> GetAll([FromQuery] bool activeOnly = false, CancellationToken cancellationToken = default)
    {
        var rates = await _listHandler.Handle(new ListShippingRatesQuery(activeOnly), cancellationToken);
        return Ok(rates.Select(Map).ToList());
    }

    /// <summary>Lists a filtered page of shipping rates for the administrative table.</summary>
    [HttpGet("admin/page")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PagedResponse<ShippingRateResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<ShippingRateResponse>>> GetAdminPage(
        [FromQuery] int pageSize = 10,
        [FromQuery] string? continuationToken = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var page = await _listHandler.HandleAdminPage(
                pageSize,
                continuationToken,
                search,
                isActive,
                cancellationToken);
            return Ok(new PagedResponse<ShippingRateResponse>(
                page.Items.Select(Map).ToArray(),
                page.ContinuationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid administrative shipping rates query",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    /// <summary>Gets a shipping rate by Indian state or territory code.</summary>
    [HttpGet("{stateCode}")]
    [ProducesResponseType(typeof(ShippingRateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ShippingRateResponse>> GetByState(string stateCode, CancellationToken cancellationToken)
    {
        var rate = await _getHandler.Handle(new GetShippingRateQuery(stateCode), cancellationToken);
        return rate is null
            ? NotFound(new ProblemDetails { Title = "Shipping rate not found", Status = StatusCodes.Status404NotFound })
            : Ok(Map(rate));
    }

    /// <summary>Creates or reactivates a shipping rate.</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(StateCodeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Create([FromBody] CreateShippingRateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var id = await _createHandler.Handle(new CreateShippingRateCommand(request.StateCode, request.ShippingCharge, request.StateName), cancellationToken);
            logger.LogInformation("Shipping rate mutation completed. Operation: {Operation}", "Create");
            return CreatedAtAction(nameof(GetByState), new { stateCode = id }, new StateCodeResponse(id));
        }
        catch (ArgumentException ex) { return BadRequest(new ProblemDetails { Title = "Invalid shipping rate", Detail = ex.Message, Status = 400 }); }
        catch (InvalidOperationException ex) { return Conflict(new ProblemDetails { Title = "Duplicate shipping rate", Detail = ex.Message, Status = 409 }); }
    }

    /// <summary>Updates a shipping rate.</summary>
    [HttpPut("{stateCode}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Update(string stateCode, [FromBody] UpdateShippingRateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _updateHandler.Handle(new UpdateShippingRateCommand(stateCode, request.ShippingCharge, request.StateName), cancellationToken);
            logger.LogInformation("Shipping rate mutation completed. Operation: {Operation}", "Update");
            return Ok(new MessageResponse("Shipping rate updated successfully."));
        }
        catch (ArgumentException ex) { return BadRequest(new ProblemDetails { Title = "Invalid shipping rate", Detail = ex.Message, Status = 400 }); }
        catch (KeyNotFoundException ex) { return NotFound(new ProblemDetails { Title = "Shipping rate not found", Detail = ex.Message, Status = 404 }); }
    }

    /// <summary>Deactivates a shipping rate.</summary>
    [HttpDelete("{stateCode}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Deactivate(string stateCode, CancellationToken cancellationToken)
    {
        try
        {
            await _deactivateHandler.Handle(new DeactivateShippingRateCommand(stateCode), cancellationToken);
            logger.LogInformation("Shipping rate mutation completed. Operation: {Operation}", "Deactivate");
            return Ok(new MessageResponse("Shipping rate deactivated successfully."));
        }
        catch (KeyNotFoundException ex) { return NotFound(new ProblemDetails { Title = "Shipping rate not found", Detail = ex.Message, Status = 404 }); }
    }

    private static ShippingRateResponse Map(ShippingRate rate) => new(rate.Id, rate.StateCode, rate.StateName, rate.ShippingCharge, rate.IsActive, rate.CreatedAtUtc, rate.UpdatedAtUtc);
}
