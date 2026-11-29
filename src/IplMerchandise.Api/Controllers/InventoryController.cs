
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using IplMerchandise.Api.Contracts.Inventory;
using IplMerchandise.Api.Contracts.Common;
using IplMerchandise.Application.Features.Inventory.Commands;
using IplMerchandise.Application.Features.Inventory.Queries;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Application.Abstractions.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IplMerchandise.Api.Controllers;

/// <summary>
/// Provides API endpoints for inventory management.
/// </summary>
[ApiController]
[Route("api/inventory")]
[Route("api/v1/inventory")]
public sealed class InventoryController : ControllerBase
{
    private readonly AdjustInventoryStockCommandHandler _adjustInventoryStockHandler;
    private readonly GetInventoryQueryHandler _getInventoryHandler;
    private readonly GetAdminInventoryPageQueryHandler _getAdminInventoryPageHandler;

    /// <summary>
    /// Initializes a new instance of the InventoryController.
    /// </summary>
    public InventoryController(
        AdjustInventoryStockCommandHandler adjustInventoryStockHandler,
        GetInventoryQueryHandler getInventoryHandler,
        GetAdminInventoryPageQueryHandler getAdminInventoryPageHandler)
    {
        _adjustInventoryStockHandler = adjustInventoryStockHandler;
        _getInventoryHandler = getInventoryHandler;
        _getAdminInventoryPageHandler = getAdminInventoryPageHandler;
    }

    /// <summary>
    /// Adjusts stock for a product variant.
    /// </summary>
    [HttpPost("adjustments")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(InventoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<InventoryResponse>> AdjustStock(
        [FromBody] AdjustInventoryStockRequest request,
        [Required, FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ifMatch))
            return BadRequest(new ProblemDetails
            {
                Title = "Missing If-Match header",
                Detail = "Supply the inventory ETag returned by the inventory endpoint.",
                Status = StatusCodes.Status400BadRequest
            });

        try
        {
            var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(actor))
                return Unauthorized(new ProblemDetails { Title = "Authenticated actor claim is missing", Status = StatusCodes.Status401Unauthorized });

            var command = new AdjustInventoryStockCommand(
                request.FranchiseId,
                request.ProductId,
                request.VariantId,
                request.OnHandQuantity,
                request.ChangeReason,
                actor,
                ifMatch,
                request.Remarks,
                request.ReferenceId);

            var inventoryId = await _adjustInventoryStockHandler.Handle(
                command,
                cancellationToken);

            var inventory = await _getInventoryHandler.Handle(
                new GetInventoryQuery(request.FranchiseId),
                cancellationToken);

            var updatedInventory = inventory.FirstOrDefault(
                item => item.Id == inventoryId);

            if (updatedInventory is null)
            {
                return Problem(
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Inventory update could not be retrieved.",
                    detail: "The stock adjustment was processed, but the updated inventory record could not be retrieved.");
            }

            if (!string.IsNullOrWhiteSpace(updatedInventory.ETag))
                Response.Headers.ETag = $"\"{updatedInventory.ETag.Trim('"')}\"";
            return Ok(ToResponse(updatedInventory));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid inventory adjustment.",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Inventory reference not found.",
                Detail = exception.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (StaleWriteException exception)
        {
            return StatusCode(StatusCodes.Status412PreconditionFailed, new ProblemDetails
            {
                Title = "Inventory was modified",
                Detail = exception.Message,
                Status = StatusCodes.Status412PreconditionFailed
            });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Inventory adjustment conflict.",
                Detail = exception.Message,
                Status = StatusCodes.Status409Conflict
            });
        }
    }

    /// <summary>
    /// Retrieves inventory items belonging to a franchise.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(IReadOnlyList<InventoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<InventoryResponse>>> GetInventory(
        [FromQuery] string franchiseId,
        CancellationToken cancellationToken)
    {
        try
        {
            var inventory = await _getInventoryHandler.Handle(
                new GetInventoryQuery(franchiseId),
                cancellationToken);

            var response = inventory
                .Select(ToResponse)
                .ToList();

            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid inventory query.",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    /// <summary>Retrieves a filtered page of inventory for the administrative table.</summary>
    [HttpGet("admin/page")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PagedResponse<InventoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<InventoryResponse>>> GetAdminPage(
        [FromQuery] string franchiseId,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? continuationToken = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var page = await _getAdminInventoryPageHandler.Handle(
                franchiseId,
                pageSize,
                continuationToken,
                search,
                cancellationToken);
            return Ok(new PagedResponse<InventoryResponse>(
                page.Items.Select(ToResponse).ToArray(),
                page.ContinuationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid administrative inventory query.",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    private static InventoryResponse ToResponse(InventoryItem inventory)
    {
        return new InventoryResponse(
            inventory.Id,
            inventory.FranchiseId,
            inventory.ProductId,
            inventory.VariantId,
            inventory.OnHandQuantity,
            inventory.ReservedQuantity,
            inventory.SellableQuantity,
            inventory.UpdatedAtUtc,
            inventory.ETag);
    }
}
