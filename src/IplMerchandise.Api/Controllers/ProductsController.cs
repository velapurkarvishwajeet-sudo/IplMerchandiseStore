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
    private readonly UpdateProductCommandHandler _updateProductHandler;
    private readonly DeactivateProductCommandHandler _deactivateProductHandler;
    private readonly UpdateProductPriceCommandHandler _updatePriceHandler;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly ILogger<ProductsController> _logger;

    /// <summary>
    /// Initializes a new instance of the ProductsController.
    /// </summary>
    public ProductsController(
        CreateProductCommandHandler createProductHandler,
        GetProductsQueryHandler getProductsHandler,
        UpdateProductCommandHandler updateProductHandler,
        DeactivateProductCommandHandler deactivateProductHandler,
        UpdateProductPriceCommandHandler updatePriceHandler,
        IInventoryRepository inventoryRepository,
        ILogger<ProductsController> logger)
    {
        ArgumentNullException.ThrowIfNull(createProductHandler);
        ArgumentNullException.ThrowIfNull(getProductsHandler);

        _createProductHandler = createProductHandler;
        _getProductsHandler = getProductsHandler;
        _updateProductHandler = updateProductHandler;
        _deactivateProductHandler = deactivateProductHandler;
        _updatePriceHandler = updatePriceHandler;
        _inventoryRepository = inventoryRepository;
        _logger = logger;
    }

    /// <summary>Lists all products, including inactive products, for administrators.</summary>
    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ProductListingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductListingResponse>> GetAllForAdmin(
        [FromQuery] int pageSize = 10,
        [FromQuery] string? continuationToken = null,
        [FromQuery] string? search = null,
        [FromQuery] string? productType = null,
        [FromQuery] string? franchiseId = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        if (pageSize is < 1 or > 50)
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid page size",
                Detail = "pageSize must be between 1 and 50.",
                Status = StatusCodes.Status400BadRequest
            });
        if (continuationToken?.Length > 8192)
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid continuation token",
                Detail = "The continuation token exceeds the supported length.",
                Status = StatusCodes.Status400BadRequest
            });

        try
        {
            var page = await _getProductsHandler.HandleAdminPage(
                pageSize,
                continuationToken,
                search,
                productType,
                franchiseId,
                isActive,
                cancellationToken);
            var responses = new List<ProductResponse>(page.Items.Count);
            foreach (var product in page.Items)
                responses.Add(await ToResponseAsync(product, cancellationToken));

            if (!string.IsNullOrEmpty(page.ContinuationToken))
                Response.Headers.Append("X-Next-Continuation-Token", page.ContinuationToken);
            return Ok(new ProductListingResponse(responses, page.ContinuationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid administrative product query",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    /// <summary>Updates product catalogue fields and variants using an ETag precondition.</summary>
    [HttpPut("{franchiseId}/{productId}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<ProductResponse>> Update(
        string franchiseId,
        string productId,
        [Required, FromHeader(Name = "If-Match")] string? ifMatch,
        [FromBody] UpdateProductRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ifMatch))
            return BadRequest(new ProblemDetails
            {
                Title = "Missing If-Match header",
                Detail = "Supply the product ETag returned by the administrative product listing.",
                Status = StatusCodes.Status400BadRequest
            });

        try
        {
            var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(actor))
                return Unauthorized(new ProblemDetails
                {
                    Title = "Authenticated actor claim is missing",
                    Status = StatusCodes.Status401Unauthorized
                });

            var product = await _updateProductHandler.Handle(
                new UpdateProductCommand(
                    franchiseId,
                    productId,
                    request.Name,
                    request.Description,
                    request.ImageUrl,
                    request.ProductType,
                    request.Price,
                    request.IsActive,
                    [.. request.Variants.Select(variant => new ProductVariantInput(
                        variant.Id,
                        variant.SKU,
                        variant.Size,
                        variant.EditionSize,
                        variant.IsActive))],
                    ifMatch,
                    actor),
                cancellationToken);
            if (!string.IsNullOrWhiteSpace(product.ETag))
                Response.Headers.ETag = FormatETag(product.ETag);
            _logger.LogInformation("Product mutation completed. Operation: {Operation}", "Update");
            return Ok(await ToResponseAsync(product, cancellationToken));
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Product not found",
                Detail = exception.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (StaleWriteException exception)
        {
            return StatusCode(StatusCodes.Status412PreconditionFailed, new ProblemDetails
            {
                Title = "Product was modified",
                Detail = exception.Message,
                Status = StatusCodes.Status412PreconditionFailed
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
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid product details",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    /// <summary>Deactivates a product without deleting its related history.</summary>
    [HttpDelete("{franchiseId}/{productId}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> Deactivate(
        string franchiseId,
        string productId,
        [Required, FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ifMatch))
            return BadRequest(new ProblemDetails
            {
                Title = "Missing If-Match header",
                Detail = "Supply the product ETag returned by the administrative product listing.",
                Status = StatusCodes.Status400BadRequest
            });

        try
        {
            var product = await _deactivateProductHandler.Handle(
                new DeactivateProductCommand(franchiseId, productId, ifMatch),
                cancellationToken);
            if (!string.IsNullOrWhiteSpace(product.ETag))
                Response.Headers.ETag = FormatETag(product.ETag);
            _logger.LogInformation("Product mutation completed. Operation: {Operation}", "Deactivate");
            return NoContent();
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Product not found",
                Detail = exception.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (StaleWriteException exception)
        {
            return StatusCode(StatusCodes.Status412PreconditionFailed, new ProblemDetails
            {
                Title = "Product was modified",
                Detail = exception.Message,
                Status = StatusCodes.Status412PreconditionFailed
            });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid product identifier",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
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

            _logger.LogInformation("Product mutation completed. Operation: {Operation}", "Create");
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
            if (!string.IsNullOrWhiteSpace(product.ETag))
                Response.Headers.ETag = FormatETag(product.ETag);
            _logger.LogInformation("Product mutation completed. Operation: {Operation}", "UpdatePrice");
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

    private static string FormatETag(string etag) =>
        $"\"{etag.Trim().Trim('"')}\"";
}
