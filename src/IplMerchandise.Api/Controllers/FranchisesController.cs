using IplMerchandise.Api.Contracts.Common;
using IplMerchandise.Api.Contracts.Franchises;
using IplMerchandise.Application.Features.Franchises.Commands;
using IplMerchandise.Application.Features.Franchises.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IplMerchandise.Api.Controllers;

/// <summary>
/// Provides API endpoints for managing IPL franchises.
/// </summary>
/// <remarks>
/// Initializes a new instance of the FranchisesController.
/// </remarks>
[ApiController]
[Route("api/[controller]")]
[Route("api/v1/[controller]")]
public sealed class FranchisesController(
    CreateFranchiseCommandHandler createFranchiseHandler,
    GetFranchisesQueryHandler getFranchisesHandler,
    UpdateFranchiseCommandHandler updateFranchiseHandler,
    DeactivateFranchiseCommandHandler deactivateFranchiseHandler,
    ILogger<FranchisesController> logger) : ControllerBase
{
    private readonly CreateFranchiseCommandHandler _createFranchiseHandler = createFranchiseHandler;
    private readonly GetFranchisesQueryHandler _getFranchisesHandler = getFranchisesHandler;
    private readonly UpdateFranchiseCommandHandler _updateFranchiseHandler = updateFranchiseHandler;
    private readonly DeactivateFranchiseCommandHandler _deactivateFranchiseHandler = deactivateFranchiseHandler;

    /// <summary>
    /// Creates a new IPL franchise.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(FranchiseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FranchiseResponse>> Create(
        [FromBody] CreateFranchiseRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = new CreateFranchiseCommand(
                request.Name,
                request.Code,
                request.Description,
                request.LogoUrl,
                request.IsActive);

            var franchiseId = await _createFranchiseHandler.Handle(
                command,
                cancellationToken);

            var response = new FranchiseResponse(
                franchiseId,
                request.Name.Trim(),
                request.Code.Trim().ToUpperInvariant(),
                request.Description,
                request.LogoUrl,
                request.IsActive);

            logger.LogInformation("Franchise mutation completed. Operation: {Operation}", "Create");
            return CreatedAtAction(
                nameof(GetAll),
                new { activeOnly = false },
                response);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Franchise already exists.",
                Detail = exception.Message,
                Status = StatusCodes.Status409Conflict
            });
        }
    }

    /// <summary>
    /// Retrieves all franchises, optionally filtering to active franchises.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<FranchiseResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FranchiseResponse>>> GetAll(
        [FromQuery] bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = new GetFranchisesQuery(activeOnly);

        var franchises = await _getFranchisesHandler.Handle(
            query,
            cancellationToken);

        var response = franchises
            .Select(franchise => new FranchiseResponse(
                franchise.Id,
                franchise.Name,
                franchise.Code,
                franchise.Description,
                franchise.LogoUrl,
                franchise.IsActive))
            .ToList();

        return Ok(response);
    }

    /// <summary>
    /// Retrieves all franchises, including inactive franchises, for administrators.
    /// </summary>
    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(IReadOnlyList<FranchiseResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<FranchiseResponse>>> GetAllForAdmin(
        CancellationToken cancellationToken)
    {
        var franchises = await _getFranchisesHandler.Handle(
            new GetFranchisesQuery(false),
            cancellationToken);

        return Ok(franchises
            .Select(franchise => new FranchiseResponse(
                franchise.Id,
                franchise.Name,
                franchise.Code,
                franchise.Description,
                franchise.LogoUrl,
                franchise.IsActive))
            .ToList());
    }

    /// <summary>Retrieves a filtered page for the administrative franchise table.</summary>
    [HttpGet("admin/page")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PagedResponse<FranchiseResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<FranchiseResponse>>> GetAdminPage(
        [FromQuery] int pageSize = 10,
        [FromQuery] string? continuationToken = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (continuationToken?.Length > 8192)
                throw new ArgumentException("The continuation token exceeds the supported length.", nameof(continuationToken));

            var page = await _getFranchisesHandler.HandleAdminPage(
                pageSize,
                continuationToken,
                search,
                isActive,
                cancellationToken);

            return Ok(new PagedResponse<FranchiseResponse>(
                page.Items.Select(franchise => new FranchiseResponse(
                    franchise.Id,
                    franchise.Name,
                    franchise.Code,
                    franchise.Description,
                    franchise.LogoUrl,
                    franchise.IsActive)).ToArray(),
                page.ContinuationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid administrative franchise query",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    /// <summary>
    /// Updates a franchise's details and active status.
    /// </summary>
    [HttpPut("{franchiseId}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(FranchiseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FranchiseResponse>> Update(
        string franchiseId,
        [FromBody] UpdateFranchiseRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var franchise = await _updateFranchiseHandler.Handle(
                new UpdateFranchiseCommand(
                    franchiseId,
                    request.Name,
                    request.Code,
                    request.Description,
                    request.LogoUrl,
                    request.IsActive),
                cancellationToken);

            if (franchise is null)
                return NotFound();

            logger.LogInformation("Franchise mutation completed. Operation: {Operation}", "Update");
            return Ok(new FranchiseResponse(
                franchise.Id,
                franchise.Name,
                franchise.Code,
                franchise.Description,
                franchise.LogoUrl,
                franchise.IsActive));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Franchise code is already in use.",
                Detail = exception.Message,
                Status = StatusCodes.Status409Conflict
            });
        }
    }

    /// <summary>
    /// Deactivates a franchise without deleting its related product or order records.
    /// </summary>
    [HttpDelete("{franchiseId}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(
        string franchiseId,
        CancellationToken cancellationToken)
    {
        var deactivated = await _deactivateFranchiseHandler.Handle(
            new DeactivateFranchiseCommand(franchiseId),
            cancellationToken);

        if (deactivated)
            logger.LogInformation("Franchise mutation completed. Operation: {Operation}", "Deactivate");
        return deactivated ? NoContent() : NotFound();
    }
}
