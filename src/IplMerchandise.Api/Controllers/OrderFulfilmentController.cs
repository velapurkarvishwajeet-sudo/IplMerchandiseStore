using IplMerchandise.Api.Contracts.Common;
using IplMerchandise.Api.Contracts.Orders;
using IplMerchandise.Application.Features.Orders.Commands;
using IplMerchandise.Application.Features.Orders.Queries;
using IplMerchandise.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IplMerchandise.Api.Controllers;

/// <summary>Provides administrative order fulfilment transitions.</summary>
/// <remarks>Initializes the fulfilment controller.</remarks>
[ApiController]
[Route("api/admin/orders")]
[Route("api/v1/admin/orders")]
[Authorize(Roles = "Admin")]
public sealed class OrderFulfilmentController(
    UpdateOrderStatusCommandHandler handler,
    ReconcileCheckoutCommandHandler reconcileHandler,
    GetAdminOrdersQueryHandler getAdminOrdersHandler,
    ILogger<OrderFulfilmentController> logger) : ControllerBase
{
    private readonly UpdateOrderStatusCommandHandler _handler = handler;
    private readonly ReconcileCheckoutCommandHandler _reconcileHandler = reconcileHandler;
    private readonly GetAdminOrdersQueryHandler _getAdminOrdersHandler = getAdminOrdersHandler;

    /// <summary>Lists all orders for administrative fulfilment.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(OrderListingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OrderListingResponse>> GetAllForAdmin(
        [FromQuery] int pageSize = 10,
        [FromQuery] string? continuationToken = null,
        [FromQuery] OrderStatus? status = null,
        [FromQuery] string? search = null,
        [FromQuery] string? customer = null,
        [FromQuery] string sortDirection = "desc",
        CancellationToken cancellationToken = default)
    {
        try
        {
            var page = await _getAdminOrdersHandler.Handle(
                new GetAdminOrdersQuery(pageSize, continuationToken, status, search, customer, sortDirection),
                cancellationToken);
            return Ok(new OrderListingResponse(
                page.Items.Select(OrderResponseMapper.Map).ToArray(),
                page.ContinuationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid administrative order query",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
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
            logger.LogInformation("Order fulfilment mutation completed. Operation: {Operation}; TargetStatus: {TargetStatus}", "UpdateStatus", status);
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
        if (reconciledCount > 0)
            logger.LogInformation("Checkout reconciliation completed. ReconciledCount: {ReconciledCount}", reconciledCount);
        return Ok(new ReconciliationResponse(reconciledCount));
    }
}
