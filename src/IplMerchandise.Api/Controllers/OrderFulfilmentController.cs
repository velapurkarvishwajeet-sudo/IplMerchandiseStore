using IplMerchandise.Api.Contracts.Common;
using IplMerchandise.Application.Features.Orders.Commands;
using IplMerchandise.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IplMerchandise.Api.Controllers;

/// <summary>Provides administrative order fulfilment transitions.</summary>
[ApiController]
[Route("api/admin/orders")]
[Route("api/v1/admin/orders")]
[Authorize(Roles = "Admin")]
public sealed class OrderFulfilmentController : ControllerBase
{
    private readonly UpdateOrderStatusCommandHandler _handler;
    private readonly ReconcileCheckoutCommandHandler _reconcileHandler;

    /// <summary>Initializes the fulfilment controller.</summary>
    public OrderFulfilmentController(UpdateOrderStatusCommandHandler handler, ReconcileCheckoutCommandHandler reconcileHandler)
    {
        _handler = handler;
        _reconcileHandler = reconcileHandler;
    }

    /// <summary>Updates an order to a valid fulfilment status.</summary>
    [HttpPost("{customerId}/{orderId}/status/{status}")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> UpdateStatus(string customerId, string orderId, OrderStatus status, CancellationToken cancellationToken)
    {
        try
        {
            await _handler.Handle(new UpdateOrderStatusCommand(customerId, orderId, status), cancellationToken);
            return Ok(new MessageResponse("Order status updated successfully."));
        }
        catch (ArgumentException ex) { return BadRequest(new ProblemDetails { Title = "Invalid status transition", Detail = ex.Message, Status = 400 }); }
        catch (KeyNotFoundException ex) { return NotFound(new ProblemDetails { Title = "Order not found", Detail = ex.Message, Status = 404 }); }
        catch (InvalidOperationException ex) { return Conflict(new ProblemDetails { Title = "Invalid status transition", Detail = ex.Message, Status = 409 }); }
    }

    /// <summary>Reconciles incomplete checkout reservations and idempotency records.</summary>
    [HttpPost("reconcile-checkouts")]
    [ProducesResponseType(typeof(ReconciliationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> ReconcileCheckouts(CancellationToken cancellationToken)
    {
        var reconciledCount = await _reconcileHandler.Handle(new ReconcileCheckoutCommand(), cancellationToken);
        return Ok(new ReconciliationResponse(reconciledCount));
    }
}
