using IplMerchandise.Api.Contracts.Franchises;
using IplMerchandise.Application.Features.Franchises.Commands;
using IplMerchandise.Application.Features.Franchises.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IplMerchandise.Api.Controllers;

/// <summary>
/// Provides API endpoints for managing IPL franchises.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Route("api/v1/[controller]")]
public sealed class FranchisesController : ControllerBase
{
    private readonly CreateFranchiseCommandHandler _createFranchiseHandler;
    private readonly GetFranchisesQueryHandler _getFranchisesHandler;

    /// <summary>
    /// Initializes a new instance of the FranchisesController.
    /// </summary>
    public FranchisesController(
        CreateFranchiseCommandHandler createFranchiseHandler,
        GetFranchisesQueryHandler getFranchisesHandler)
    {
        _createFranchiseHandler = createFranchiseHandler;
        _getFranchisesHandler = getFranchisesHandler;
    }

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
}
