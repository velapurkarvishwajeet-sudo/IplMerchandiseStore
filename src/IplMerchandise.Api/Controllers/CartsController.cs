using System.Security.Claims;
using IplMerchandise.Api.Contracts.Cart;
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Cart.Commands;
using IplMerchandise.Application.Features.Cart.Queries;
using IplMerchandise.Application.Features.Customers.Queries;

namespace IplMerchandise.Api.Controllers;

/// <summary>
/// Provides shopping cart management endpoints.
/// </summary>
/// <remarks>
/// Initializes the carts controller.
/// </remarks>
[ApiController]
[Route("api/cart")]
[Route("api/v1/cart")]
[Authorize(Roles = "Customer")]
public sealed class CartsController(
    GetCustomerByIdentityUserIdQueryHandler getCustomerHandler,
    AddCartItemCommandHandler addItemHandler,
    UpdateCartItemQuantityCommandHandler updateQuantityHandler,
    RemoveCartItemCommandHandler removeItemHandler,
    GetCartQueryHandler getCartHandler,
    ClearCartCommandHandler clearCartHandler,
    IProductRepository productRepository,
    IInventoryRepository inventoryRepository,
    ILogger<CartsController> logger) : ControllerBase
{
    private readonly GetCustomerByIdentityUserIdQueryHandler _getCustomerHandler = getCustomerHandler;
    private readonly AddCartItemCommandHandler _addItemHandler = addItemHandler;
    private readonly UpdateCartItemQuantityCommandHandler _updateQuantityHandler = updateQuantityHandler;
    private readonly RemoveCartItemCommandHandler _removeItemHandler = removeItemHandler;
    private readonly GetCartQueryHandler _getCartHandler = getCartHandler;
    private readonly ClearCartCommandHandler _clearCartHandler = clearCartHandler;
    private readonly IProductRepository _productRepository = productRepository;
    private readonly IInventoryRepository _inventoryRepository = inventoryRepository;

    /// <summary>
    /// Gets the authenticated customer's shopping cart.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyCart(
        CancellationToken cancellationToken)
    {
        var customer = await GetCustomerAsync(cancellationToken);

        if (customer is null)
            return NotFound(new ProblemDetails { Title = "Customer profile not found", Status = 404 });

        var cart = await _getCartHandler.Handle(
            new GetCartQuery(customer.Id),
            cancellationToken);

        if (cart is null)
            return NotFound(new ProblemDetails { Title = "Shopping cart not found", Status = 404 });

        SetETagHeader(cart.ETag);
        var productsById = new Dictionary<(string FranchiseId, string ProductId), Domain.Entities.Product>();
        var inventoryByVariant = new Dictionary<(string FranchiseId, string ProductId, string VariantId), Domain.Entities.InventoryItem>();

        foreach (var franchiseGroup in cart.Items
            .Where(item => !string.IsNullOrWhiteSpace(item.FranchiseId))
            .GroupBy(item => item.FranchiseId))
        {
            var franchiseId = franchiseGroup.Key;
            var products = await _productRepository.GetByIdsAsync(
                franchiseId,
                franchiseGroup.Select(item => item.ProductId).Distinct().ToArray(),
                cancellationToken);

            foreach (var product in products)
                productsById[(franchiseId, product.Id)] = product;

            var inventoryItems = await _inventoryRepository.GetByProductVariantsAsync(
                franchiseId,
                franchiseGroup.Select(item => (item.ProductId, item.VariantId)).Distinct().ToArray(),
                cancellationToken);

            foreach (var inventory in inventoryItems)
                inventoryByVariant[(franchiseId, inventory.ProductId, inventory.VariantId)] = inventory;
        }

        var items = new List<CartItemResponse>(cart.Items.Count);

        foreach (var item in cart.Items)
        {
            productsById.TryGetValue((item.FranchiseId, item.ProductId), out var product);

            var variant = product?.Variants.FirstOrDefault(candidate => candidate.Id == item.VariantId);

            inventoryByVariant.TryGetValue((item.FranchiseId, item.ProductId, item.VariantId), out var inventory);

            var currentPrice = product?.Price;
            var currentStock = inventory?.SellableQuantity;

            var available = product is { IsActive: true }
                            && variant is { IsActive: true }
                            && currentStock.HasValue
                            && currentStock.Value >= item.Quantity;

            items.Add(
                new CartItemResponse(
                    item.Id,
                    item.ProductId,
                    item.VariantId,
                    item.Quantity,
                    item.UnitPriceAtAdd,
                    item.AvailableQuantityAtAdd,
                    item.UnitPriceAtAdd * item.Quantity,
                    currentPrice, currentStock, available,
                    currentPrice.HasValue && currentPrice.Value != item.UnitPriceAtAdd,
                    currentStock.HasValue && currentStock.Value != item.AvailableQuantityAtAdd));
        }

        return Ok(MapResponse(cart, items));
    }

    /// <summary>
    /// Adds a product variant to the authenticated customer's cart.
    /// </summary>
    [HttpPost("items")]
    [ProducesResponseType(typeof(CartMutationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> AddItem(
        AddCartItemRequest request,
        [Required, FromHeader(Name = "Idempotency-Key")] string? requestId,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        [FromHeader(Name = "If-None-Match")] string? ifNoneMatch,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 128)
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid idempotency key",
                Detail = "Supply a unique Idempotency-Key of at most 128 characters.",
                Status = 400
            });

        string? expectedETag = null;
        var requireCartMissing = false;

        if (Request.Path.StartsWithSegments("/api/v1"))
        {
            var hasMatch = !string.IsNullOrWhiteSpace(ifMatch);
            var hasNoneMatch = !string.IsNullOrWhiteSpace(ifNoneMatch);

            if (hasMatch == hasNoneMatch)
                return BadRequest(new ProblemDetails
                {
                    Title = "Invalid cart precondition",
                    Detail = "Supply exactly one of If-Match with the current cart ETag or If-None-Match: * when creating a cart.",
                    Status = 400
                });

            if (hasMatch)
            {
                expectedETag = NormalizeEntityTag(ifMatch);

                if (expectedETag is null)
                    return BadRequest(new ProblemDetails
                    {
                        Title = "Invalid cart ETag",
                        Detail = "If-Match must contain one strong cart ETag.",
                        Status = 400
                    });
            }
            else if (!string.Equals(ifNoneMatch!.Trim(), "*", StringComparison.Ordinal))
            {
                return BadRequest(new ProblemDetails
                {
                    Title = "Invalid cart precondition",
                    Detail = "If-None-Match must be * when creating a cart.",
                    Status = 400
                });
            }
            else
            {
                requireCartMissing = true;
            }
        }

        var customer = await GetCustomerAsync(cancellationToken);

        if (customer is null)
            return NotFound(new ProblemDetails
            {
                Title = "Customer profile not found",
                Status = 404
            });

        return await ExecuteMutationAsync(
            customer.Id,
            "AddItem",
            "Item added to cart successfully.",
            token => _addItemHandler.Handle(
                new AddCartItemCommand(
                    customer.Id,
                    request.FranchiseId,
                    request.ProductId,
                    request.VariantId,
                    request.Quantity,
                    requestId,
                    expectedETag,
                    requireCartMissing),
                token),
            cancellationToken);
    }

    /// <summary>
    /// Updates the quantity of a product variant in the cart.
    /// </summary>
    [HttpPut("items/{variantId}")]
    [ProducesResponseType(typeof(CartMutationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> UpdateItemQuantity(
        string variantId,
        UpdateCartItemQuantityRequest request,
        [Required, FromHeader(Name = "Idempotency-Key")] string? requestId,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 128)
            return BadRequest(new ProblemDetails { Title = "Invalid idempotency key", Detail = "Supply a unique Idempotency-Key of at most 128 characters.", Status = 400 });
        var expectedETag = Request.Path.StartsWithSegments("/api/v1") ? NormalizeEntityTag(ifMatch) : null;
        if (Request.Path.StartsWithSegments("/api/v1") && expectedETag is null)
            return BadRequest(new ProblemDetails { Title = "Missing or invalid If-Match header", Detail = "Supply the current strong cart ETag from the cart response.", Status = 400 });
        var customer = await GetCustomerAsync(cancellationToken);

        if (customer is null)
            return NotFound(new ProblemDetails { Title = "Customer profile not found", Status = 404 });

        return await ExecuteMutationAsync(
            customer.Id,
            "UpdateItemQuantity",
            "Cart item quantity updated successfully.",
            token => _updateQuantityHandler.Handle(
                new UpdateCartItemQuantityCommand(
                    customer.Id,
                    variantId,
                    request.Quantity,
                    requestId,
                    expectedETag),
                token),
            cancellationToken);
    }

    /// <summary>
    /// Removes a product variant from the authenticated customer's cart.
    /// </summary>
    [HttpDelete("items/{variantId}")]
    [ProducesResponseType(typeof(CartMutationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> RemoveItem(
        string variantId,
        [Required, FromHeader(Name = "Idempotency-Key")] string? requestId,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 128)
            return BadRequest(new ProblemDetails { Title = "Invalid idempotency key", Detail = "Supply a unique Idempotency-Key of at most 128 characters.", Status = 400 });
        var expectedETag = Request.Path.StartsWithSegments("/api/v1") ? NormalizeEntityTag(ifMatch) : null;
        if (Request.Path.StartsWithSegments("/api/v1") && expectedETag is null)
            return BadRequest(new ProblemDetails { Title = "Missing or invalid If-Match header", Detail = "Supply the current strong cart ETag from the cart response.", Status = 400 });
        var customer = await GetCustomerAsync(cancellationToken);

        if (customer is null)
            return NotFound(new ProblemDetails { Title = "Customer profile not found", Status = 404 });

        return await ExecuteMutationAsync(
            customer.Id,
            "RemoveItem",
            "Cart item removed successfully.",
            token => _removeItemHandler.Handle(
                new RemoveCartItemCommand(customer.Id, variantId, requestId, expectedETag),
                token),
            cancellationToken);
    }

    /// <summary>
    /// Removes all items from the authenticated customer's cart.
    /// </summary>
    [HttpDelete]
    [ProducesResponseType(typeof(CartMutationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> ClearCart(
        [Required, FromHeader(Name = "Idempotency-Key")] string? requestId,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken cancellationToken)
    {
        var isVersionedApi = Request.Path.StartsWithSegments("/api/v1");
        if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 128)
            return BadRequest(new ProblemDetails { Title = "Invalid idempotency key", Detail = "Supply a unique Idempotency-Key of at most 128 characters.", Status = 400 });
        var expectedETag = isVersionedApi ? NormalizeEntityTag(ifMatch) : null;
        if (isVersionedApi && expectedETag is null)
            return BadRequest(new ProblemDetails { Title = "Missing or invalid If-Match header", Detail = "Supply the current strong cart ETag from the cart response.", Status = 400 });
        var customer = await GetCustomerAsync(cancellationToken);

        if (customer is null)
            return NotFound(new ProblemDetails { Title = "Customer profile not found", Status = 404 });

        return await ExecuteMutationAsync(
            customer.Id,
            "ClearCart",
            "Cart cleared successfully.",
            token => _clearCartHandler.Handle(
                new ClearCartCommand(customer.Id, requestId, expectedETag),
                token),
            cancellationToken);
    }

    private async Task<Domain.Entities.Customer?> GetCustomerAsync(
        CancellationToken cancellationToken)
    {
        var identityUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            throw new InvalidOperationException(
                "The authenticated user identifier claim is missing.");
        }

        return await _getCustomerHandler.Handle(
            new GetCustomerByIdentityUserIdQuery(identityUserId),
            cancellationToken);
    }

    private async Task<IActionResult> ExecuteMutationAsync(
        string customerId,
        string operation,
        string successMessage,
        Func<CancellationToken, Task> mutate,
        CancellationToken cancellationToken)
    {
        try
        {
            await mutate(cancellationToken);
            logger.LogInformation("Cart mutation completed. Operation: {Operation}", operation);
            return await CartMutationResponseAsync(customerId, successMessage, cancellationToken);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Cart reference not found",
                Detail = exception.Message,
                Status = 404
            });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid cart mutation",
                Detail = exception.Message,
                Status = 400
            });
        }
        catch (StaleWriteException exception)
        {
            return StatusCode(412, new ProblemDetails
            {
                Title = "Cart was modified",
                Detail = exception.Message,
                Status = 412
            });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Cart mutation conflict",
                Detail = exception.Message,
                Status = 409
            });
        }
    }

    private async Task<IActionResult> CartMutationResponseAsync(string customerId, string message, CancellationToken cancellationToken)
    {
        var cart = await _getCartHandler.Handle(new GetCartQuery(customerId), cancellationToken);
        if (cart is null)
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Cart mutation result could not be retrieved.");

        SetETagHeader(cart.ETag);
        return Ok(new CartMutationResponse(message, cart.ETag));
    }

    private void SetETagHeader(string? etag)
    {
        if (!string.IsNullOrWhiteSpace(etag))
            Response.Headers.ETag = $"\"{etag.Trim('"')}\"";
    }

    private static string? NormalizeEntityTag(string? etag)
    {
        if (string.IsNullOrWhiteSpace(etag))
            return null;

        var value = etag.Trim();
        if (value == "*" || value.StartsWith("W/", StringComparison.OrdinalIgnoreCase) || value.Contains(','))
            return null;
        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
            value = value[1..^1];
        return string.IsNullOrWhiteSpace(value) || value.Contains('"') ? null : value;
    }

    private static CartResponse MapResponse(
        IplMerchandise.Domain.Entities.Cart cart,
        IReadOnlyCollection<CartItemResponse> items)
    {
        return new CartResponse(
            cart.Id,
            cart.CustomerId,
            items,
            cart.TotalQuantity,
            cart.TotalAmount,
            cart.CreatedAtUtc,
            cart.UpdatedAtUtc,
            cart.ETag);
    }
}
