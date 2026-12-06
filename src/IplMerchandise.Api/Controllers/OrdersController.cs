using System.Security.Claims;
using IplMerchandise.Api.Contracts.Orders;
using IplMerchandise.Application.Features.Customers.Queries;
using IplMerchandise.Application.Features.Orders.Commands;
using IplMerchandise.Application.Features.Orders.Queries;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Api.Controllers;

/// <summary>Provides customer checkout and order endpoints.</summary>
[ApiController]
[Route("api/orders")]
[Route("api/v1/orders")]
[Authorize]
public sealed class OrdersController : ControllerBase
{
    private readonly GetCustomerByIdentityUserIdQueryHandler _customerHandler;
    private readonly CheckoutCommandHandler _checkoutHandler;
    private readonly GetCustomerOrdersQueryHandler _listHandler;
    private readonly GetOrderByIdQueryHandler _getHandler;
    private readonly CancelOrderCommandHandler _cancelHandler;
    private readonly ILogger<OrdersController> _logger;

    /// <summary>Initializes the orders controller.</summary>
    public OrdersController(GetCustomerByIdentityUserIdQueryHandler customerHandler, CheckoutCommandHandler checkoutHandler, GetCustomerOrdersQueryHandler listHandler, GetOrderByIdQueryHandler getHandler, CancelOrderCommandHandler cancelHandler, ILogger<OrdersController> logger)
    {
        _customerHandler = customerHandler;
        _checkoutHandler = checkoutHandler;
        _listHandler = listHandler;
        _getHandler = getHandler;
        _cancelHandler = cancelHandler;
        _logger = logger;
    }

    /// <summary>Checks out the authenticated customer's cart using COD.</summary>
    [HttpPost("checkout")]
    [Authorize(Roles = "Customer")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Checkout([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, [FromBody] CheckoutRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var isVersionedApi = Request.Path.StartsWithSegments("/api/v1");
            if (isVersionedApi && string.IsNullOrWhiteSpace(idempotencyKey))
                return BadRequest(new ProblemDetails
                {
                    Title = "Missing idempotency key",
                    Detail = "Supply the required Idempotency-Key header.",
                    Status = 400
                });

            if (request.IdempotencyKey is not null && !string.IsNullOrWhiteSpace(idempotencyKey) &&
                !string.Equals(idempotencyKey, request.IdempotencyKey, StringComparison.Ordinal))
                return BadRequest(
                    new ProblemDetails
                    {
                        Title = "Idempotency keys do not match",
                        Detail = "When both keys are supplied, the body idempotencyKey must exactly match the Idempotency-Key header.",
                        Status = 400
                    });

            var key = string.IsNullOrWhiteSpace(idempotencyKey) ? request.IdempotencyKey : idempotencyKey;
            if (string.IsNullOrWhiteSpace(key))
                return BadRequest(new ProblemDetails
                {
                    Title = "Missing idempotency key",
                    Detail = "Supply an Idempotency-Key header or legacy body idempotencyKey.",
                    Status = 400
                });

            if (key.Length > 128) return BadRequest(new ProblemDetails
            {
                Title = "Invalid idempotency key",
                Detail = "The idempotency key cannot exceed 128 characters.",
                Status = 400
            });

            var customer = await GetCustomerAsync(cancellationToken);
            if (customer is null) return NotFound(new ProblemDetails
            {
                Title = "Customer profile not found",
                Status = 404
            });

            var result = await _checkoutHandler.Handle(new CheckoutCommand(customer.Id, key, request.AddressId, request.AcceptedSubtotal), cancellationToken);
            return StatusCode(StatusCodes.Status201Created, OrderResponseMapper.Map(result.Order));
        }
        catch (ArgumentException ex)
        {
            _logger.LogInformation("Checkout request was rejected. FailureCategory: {FailureCategory}", "InvalidRequest");
            return BadRequest(new ProblemDetails { Title = "Invalid checkout request", Detail = ex.Message, Status = 400 });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogInformation("Checkout request was rejected. FailureCategory: {FailureCategory}", "MissingReference");
            return NotFound(new ProblemDetails { Title = "Checkout reference not found", Detail = ex.Message, Status = 404 });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Checkout could not be completed. FailureCategory: {FailureCategory}", "BusinessRuleOrConflict");
            return Conflict(new ProblemDetails { Title = "Checkout could not be completed", Detail = ex.Message, Status = 409 });
        }
    }

    /// <summary>Lists the authenticated customer's orders.</summary>
    [HttpGet]
    [Authorize(Roles = "Customer")]
    [ProducesResponseType(typeof(OrderListingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyOrders(
        [FromQuery] int? pageSize,
        [FromQuery] string? continuationToken,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        CancellationToken cancellationToken)
    {
        var customer = await GetCustomerAsync(cancellationToken);
        if (customer is null) return NotFound(new ProblemDetails { Title = "Customer profile not found", Status = 404 });

        var isVersioned = Request.Path.StartsWithSegments("/api/v1");
        if (!isVersioned && !pageSize.HasValue && string.IsNullOrWhiteSpace(continuationToken) && !fromUtc.HasValue && !toUtc.HasValue)
        {
            var legacyOrders = await _listHandler.Handle(new GetCustomerOrdersQuery(customer.Id), cancellationToken);
            return Ok(legacyOrders.Select(OrderResponseMapper.Map).ToList());
        }

        if (continuationToken?.Length > 8192)
            return BadRequest(new ProblemDetails { Title = "Invalid continuation token", Status = 400 });
        try
        {
            var page = await _listHandler.HandlePage(customer.Id, pageSize ?? 20, continuationToken, fromUtc, toUtc, cancellationToken);
            var responseItems = page.Items.Select(OrderResponseMapper.Map).ToList();
            if (!string.IsNullOrEmpty(page.ContinuationToken))
                Response.Headers.Append("X-Next-Continuation-Token", page.ContinuationToken);
            return isVersioned
                ? Ok(new OrderListingResponse(responseItems, page.ContinuationToken))
                : Ok(responseItems);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid order-history query", Detail = exception.Message, Status = 400 });
        }
    }

    /// <summary>Gets an owned order and status history.</summary>
    [HttpGet("{orderId}")]
    [Authorize(Roles = "Customer")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetMyOrder(string orderId, CancellationToken cancellationToken)
    {
        var customer = await GetCustomerAsync(cancellationToken);
        if (customer is null) return NotFound(new ProblemDetails { Title = "Customer profile not found", Status = 404 });
        var order = await _getHandler.Handle(new GetOrderByIdQuery(customer.Id, orderId), cancellationToken);
        return order is null
            ? NotFound(new ProblemDetails { Title = "Order not found", Status = 404 })
            : Ok(OrderResponseMapper.Map(order));
    }

    /// <summary>Cancels an eligible owned order.</summary>
    [HttpPost("{orderId}/cancel")]
    [Authorize(Roles = "Customer")]
    [ProducesResponseType(typeof(IplMerchandise.Api.Contracts.Common.MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Cancel(string orderId, CancellationToken cancellationToken)
    {
        try
        {
            var customer = await GetCustomerAsync(cancellationToken);
            if (customer is null)
                return NotFound(new ProblemDetails { Title = "Customer profile not found", Status = 404 });

            await _cancelHandler.Handle(new CancelOrderCommand(customer.Id, orderId), cancellationToken);
            _logger.LogInformation("Order mutation completed. Operation: {Operation}", "Cancel");
            return Ok(new Contracts.Common.MessageResponse("Order cancelled successfully."));
        }
        catch (KeyNotFoundException exception) { return NotFound(new ProblemDetails { Title = "Order not found", Detail = exception.Message, Status = 404 }); }
        catch (InvalidOperationException ex) { return Conflict(new ProblemDetails { Title = "Order cannot be cancelled", Detail = ex.Message, Status = 409 }); }
    }

    private async Task<Customer?> GetCustomerAsync(CancellationToken cancellationToken)
    {
        var identityUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(identityUserId)) throw new InvalidOperationException("The authenticated user identifier claim is missing.");
        return await _customerHandler.Handle(new GetCustomerByIdentityUserIdQuery(identityUserId), cancellationToken);
    }

}
