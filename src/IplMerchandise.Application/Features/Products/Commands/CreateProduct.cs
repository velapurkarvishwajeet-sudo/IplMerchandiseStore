
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Application.Features.Products.Commands;

/// <summary>
/// Represents the details required to create a product variant.
/// </summary>
public sealed record ProductVariantInput(
    string Id,
    string SKU,
    string? Size = null,
    int? EditionSize = null,
    bool IsActive = true);

/// <summary>
/// Represents a request to create a merchandise product.
/// </summary>
public sealed record CreateProductCommand(
    string FranchiseId,
    string Name,
    string? Description,
    string ProductType,
    decimal Price,
    IReadOnlyCollection<ProductVariantInput> Variants,
    bool IsActive = true,
    string? ImageUrl = null);

/// <summary>
/// Handles the creation of merchandise products.
/// </summary>
public sealed class CreateProductCommandHandler
{
    private readonly IProductRepository _productRepository;
    private readonly IFranchiseRepository _franchiseRepository;

    /// <summary>
    /// Initializes a new instance of the CreateProductCommandHandler.
    /// </summary>
    public CreateProductCommandHandler(
        IProductRepository productRepository,
        IFranchiseRepository franchiseRepository)
    {
        ArgumentNullException.ThrowIfNull(productRepository);
        ArgumentNullException.ThrowIfNull(franchiseRepository);

        _productRepository = productRepository;
        _franchiseRepository = franchiseRepository;
    }

    /// <summary>
    /// Creates a product and persists it.
    /// </summary>
    public async Task<string> Handle(
        CreateProductCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        ArgumentException.ThrowIfNullOrWhiteSpace(command.FranchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.ProductType);
        if (!MerchandiseProductTypes.IsAllowed(command.ProductType))
            throw new ArgumentException($"Product type must be one of: {string.Join(", ", MerchandiseProductTypes.Allowed)}.", nameof(command.ProductType));
        ArgumentNullException.ThrowIfNull(command.Variants);

        var franchise = await _franchiseRepository.GetByIdAsync(
            command.FranchiseId,
            cancellationToken);

        if (franchise is null)
        {
            throw new KeyNotFoundException(
                $"Franchise '{command.FranchiseId}' was not found.");
        }

        var variants = command.Variants
            .Select(variant =>
            {
                ArgumentNullException.ThrowIfNull(variant);
                if (!Guid.TryParseExact(variant.Id, "D", out _))
                    throw new ArgumentException("Variant identifiers must be GUIDs in D format.", nameof(command.Variants));
                ArgumentException.ThrowIfNullOrWhiteSpace(variant.SKU);

                return new ProductVariant(
                    variant.Id,
                    variant.SKU,
                    variant.Size,
                    variant.EditionSize,
                    variant.IsActive);
            })
            .ToList();

        var product = new Product(
            Guid.NewGuid().ToString(),
            command.FranchiseId,
            command.Name,
            command.Description,
            command.ProductType,
            variants,
            command.Price,
            command.IsActive,
            command.ImageUrl);

        var existingProducts = await _productRepository.GetByFranchiseAsync(
            command.FranchiseId,
            cancellationToken: cancellationToken);
        var existingSkus = existingProducts
            .SelectMany(existingProduct => existingProduct.Variants)
            .Select(variant => variant.SKU)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (product.Variants.Any(variant => existingSkus.Contains(variant.SKU)))
            throw new InvalidOperationException("A product variant SKU already exists within this franchise.");

        await _productRepository.AddAsync(product, cancellationToken);

        return product.Id;
    }
}
