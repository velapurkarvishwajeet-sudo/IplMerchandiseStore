using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using IplMerchandise.Api.Contracts.Products;
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Products.Commands;
using IplMerchandise.Application.Features.Products.Queries;
using IplMerchandise.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IplMerchandise.Api.Controllers;

/// <summary>
/// Provides API endpoints for managing merchandise products.
/// </summary>
[ApiController]
[Route("api/products")]
[Route("api/v1/products")]
public sealed class ProductsController : ControllerBase
{
    private readonly CreateProductCommandHandler _createProductHandler;
    private readonly GetProductsQueryHandler _getProductsHandler;
    private readonly UpdateProductPriceCommandHandler _updatePriceHandler;
    private readonly IInventoryRepository _inventoryRepository;

    /// <summary>
    /// Initializes a new instance of the ProductsController.
    /// </summary>
    public ProductsController(
        CreateProductCommandHandler createProductHandler,
        GetProductsQueryHandler getProductsHandler,
        UpdateProductPriceCommandHandler updatePriceHandler,
        IInventoryRepository inventoryRepository)
    {
        ArgumentNullException.ThrowIfNull(createProductHandler);
        ArgumentNullException.ThrowIfNull(getProductsHandler);

        _createProductHandler = createProductHandler;
        _getProductsHandler = getProductsHandler;
        _updatePriceHandler = updatePriceHandler;
        _inventoryRepository = inventoryRepository;
    }

    /// <summary>
    /// Creates a merchandise product.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductResponse>> Create(
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = new CreateProductCommand(
                request.FranchiseId,
                request.Name,
                request.Description,
                request.ProductType,
                request.Price,
                [.. request.Variants
                    .Select(variant => new ProductVariantInput(
                        variant.Id,
                        variant.SKU,
                        variant.Size,
                        variant.EditionSize,
                        variant.IsActive))],
                request.IsActive,
                request.ImageUrl);

            var productId = await _createProductHandler.Handle(
                command,
                cancellationToken);

            var products = await _getProductsHandler.Handle(
                new GetProductsQuery(request.FranchiseId),
                cancellationToken);

            var product = products.Single(item => item.Id == productId);

            var response = await ToResponseAsync(product, cancellationToken);

            return CreatedAtAction(
                nameof(GetByFranchise),
                new
                {
                    franchiseId = product.FranchiseId,
                    activeOnly = false
                },
                response);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid product details",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Franchise not found",
                Detail = exception.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Product catalogue conflict",
                Detail = exception.Message,
                Status = StatusCodes.Status409Conflict
            });
        }
    }

    /// <summary>Updates the current price using an If-Match ETag.</summary>
    [HttpPut("{franchiseId}/{productId}/price")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<ProductResponse>> UpdatePrice(
        string franchiseId,
        string productId,
        [Required, FromHeader(Name = "If-Match")] string? ifMatch,
        [FromBody] UpdateProductPriceRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ifMatch))
            return BadRequest(new ProblemDetails
            {
                Title = "Missing If-Match header",
                Detail = "Supply the product ETag returned by the catalogue endpoint.",
                Status = StatusCodes.Status400BadRequest
            });

        try
        {
            var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(actor))
                return Unauthorized(new ProblemDetails { Title = "Authenticated actor claim is missing", Status = 401 });

            var product = await _updatePriceHandler.Handle(
                new UpdateProductPriceCommand(
                    franchiseId,
                    productId,
                    request.Price,
                    actor,
                    ifMatch,
                    request.ChangeReason),
                cancellationToken);
            Response.Headers.ETag = $"\"{product.ETag}\"";
            return Ok(await ToResponseAsync(product, cancellationToken));
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new ProblemDetails { Title = "Product not found", Detail = exception.Message, Status = 404 });
        }
        catch (StaleWriteException exception)
        {
            return StatusCode(StatusCodes.Status412PreconditionFailed,
                new ProblemDetails { Title = "Product was modified", Detail = exception.Message, Status = 412 });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid product price", Detail = exception.Message, Status = 400 });
        }
    }

    /// <summary>
    /// Retrieves products across franchises, optionally filtering by franchise.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ProductListingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetByFranchise(
        [FromQuery] string? franchiseId = null,
        [FromQuery] bool activeOnly = false,
        [FromQuery] string? productType = null,
        [FromQuery] string? search = null,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? continuationToken = null,
        CancellationToken cancellationToken = default)
    {
        if (pageSize is < 1 or > 100)
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid page size",
                Detail = "pageSize must be between 1 and 100.",
                Status = StatusCodes.Status400BadRequest
            });
        if (search?.Length > 100 || productType?.Length > 50 || continuationToken?.Length > 8192)
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid catalogue filter",
                Detail = "Search, product type, or continuation token exceeds the supported length.",
                Status = StatusCodes.Status400BadRequest
            });
        if (!string.IsNullOrWhiteSpace(productType) && !MerchandiseProductTypes.IsAllowed(productType))
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid product type",
                Detail = $"Product type must be one of: {string.Join(", ", MerchandiseProductTypes.Allowed)}.",
                Status = StatusCodes.Status400BadRequest
            });

        ProductListingPage page;
        try
        {
            page = await _getProductsHandler.HandlePage(
                franchiseId,
                productType,
                search,
                pageSize,
                continuationToken,
                activeOnly,
                cancellationToken);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid catalogue query", Detail = exception.Message, Status = 400 });
        }
        var responses = new List<ProductResponse>(page.Items.Count);
        foreach (var product in page.Items)
            responses.Add(await ToResponseAsync(product, cancellationToken));

        if (!string.IsNullOrEmpty(page.ContinuationToken))
            Response.Headers.Append("X-Next-Continuation-Token", page.ContinuationToken);

        if (Request.Path.StartsWithSegments("/api/v1"))
            return Ok(new ProductListingResponse(responses, page.ContinuationToken));

        return Ok(responses);
    }

    private async Task<ProductResponse> ToResponseAsync(
        Domain.Entities.Product product,
        CancellationToken cancellationToken)
    {
        var variants = new List<ProductVariantResponse>(product.Variants.Count);
        foreach (var variant in product.Variants)
        {
            var inventory = await _inventoryRepository.GetByProductAndVariantAsync(
                product.FranchiseId, product.Id, variant.Id, cancellationToken);
            int? availableQuantity = inventory?.SellableQuantity;
            var stockStatus = !variant.IsActive || !product.IsActive || !availableQuantity.HasValue
                ? "Unavailable"
                : availableQuantity.Value == 0 ? "OutOfStock" : "InStock";
            variants.Add(new ProductVariantResponse(variant.Id, variant.SKU, variant.Size,
                variant.EditionSize, variant.IsActive, availableQuantity, stockStatus,
                product.IsActive && variant.IsActive && availableQuantity > 0));
        }

        return new ProductResponse(
            product.Id,
            product.FranchiseId,
            product.Name,
            product.Description,
            product.ProductType,
            variants,
            product.Price,
            product.IsActive,
            product.CreatedAtUtc,
            product.UpdatedAtUtc,
            product.ImageUrl,
            product.ETag);
    }
}
