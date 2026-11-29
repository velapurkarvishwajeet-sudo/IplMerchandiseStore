using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Application.Features.Products.Commands;

internal static class ProductETag
{
    public static bool Matches(string? currentETag, string expectedETag) =>
        !string.IsNullOrWhiteSpace(currentETag) &&
        string.Equals(
            Normalize(currentETag),
            Normalize(expectedETag),
            StringComparison.Ordinal);

    private static string Normalize(string etag) => etag.Trim().Trim('"');
}

/// <summary>Requests a complete administrative update to a product.</summary>
public sealed record UpdateProductCommand(
    string FranchiseId,
    string ProductId,
    string Name,
    string? Description,
    string? ImageUrl,
    string ProductType,
    decimal Price,
    bool IsActive,
    IReadOnlyCollection<ProductVariantInput> Variants,
    string ExpectedETag,
    string? ChangedBy);

/// <summary>Updates product catalogue data while retaining variant history.</summary>
public sealed class UpdateProductCommandHandler(
    IProductRepository productRepository,
    IPriceAuditRepository priceAuditRepository)
{
    /// <summary>Updates a product and records an audit if its price changes.</summary>
    public async Task<Product> Handle(
        UpdateProductCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.FranchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.ProductId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.ExpectedETag);
        ArgumentNullException.ThrowIfNull(command.Variants);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.ProductType);

        var product = await productRepository.GetByIdAsync(
            command.FranchiseId,
            command.ProductId,
            cancellationToken)
            ?? throw new KeyNotFoundException("Product was not found in the specified franchise.");

        if (!MerchandiseProductTypes.IsAllowed(command.ProductType) &&
            !string.Equals(command.ProductType, product.ProductType, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Product type must be one of: {string.Join(", ", MerchandiseProductTypes.Allowed)}.",
                nameof(command.ProductType));
        }

        if (!ProductETag.Matches(product.ETag, command.ExpectedETag))
            throw new StaleWriteException(
                "The product changed after it was read. Reload it and retry with its current ETag.");

        var variants = command.Variants.Select(input =>
        {
            ArgumentNullException.ThrowIfNull(input);
            if (!Guid.TryParseExact(input.Id, "D", out _))
                throw new ArgumentException("Variant identifiers must be GUIDs in D format.", nameof(command.Variants));

            return new ProductVariant(
                input.Id,
                input.SKU,
                input.Size,
                input.EditionSize,
                input.IsActive);
        }).ToArray();

        var otherProducts = await productRepository.GetByFranchiseAsync(
            command.FranchiseId,
            cancellationToken: cancellationToken);
        var existingSkus = otherProducts
            .Where(otherProduct => otherProduct.Id != product.Id)
            .SelectMany(otherProduct => otherProduct.Variants)
            .Select(variant => variant.SKU)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (variants.Any(variant => existingSkus.Contains(variant.SKU)))
            throw new InvalidOperationException("A product variant SKU already exists within this franchise.");

        var previousPrice = product.Price;
        product.UpdateForAdmin(
            command.Name,
            command.Description,
            command.ImageUrl,
            command.ProductType,
            command.Price,
            command.IsActive,
            variants);

        await productRepository.SaveAsync(product, cancellationToken);
        if (previousPrice != product.Price)
        {
            await priceAuditRepository.AddAsync(
                new PriceAudit(
                    product.FranchiseId,
                    product.Id,
                    previousPrice,
                    product.Price,
                    PriceChangeReason.AdministrativeUpdate,
                    changedBy: command.ChangedBy),
                cancellationToken);
        }

        return product;
    }
}

/// <summary>Requests safe deactivation of a product.</summary>
public sealed record DeactivateProductCommand(
    string FranchiseId,
    string ProductId,
    string ExpectedETag);

/// <summary>Deactivates a product without deleting its variants or order history.</summary>
public sealed class DeactivateProductCommandHandler(IProductRepository productRepository)
{
    /// <summary>Deactivates the product if its ETag is current.</summary>
    public async Task<Product> Handle(
        DeactivateProductCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.FranchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.ProductId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.ExpectedETag);

        var product = await productRepository.GetByIdAsync(
            command.FranchiseId,
            command.ProductId,
            cancellationToken)
            ?? throw new KeyNotFoundException("Product was not found in the specified franchise.");
        if (!ProductETag.Matches(product.ETag, command.ExpectedETag))
            throw new StaleWriteException(
                "The product changed after it was read. Reload it and retry with its current ETag.");

        if (product.IsActive)
        {
            product.Deactivate();
            await productRepository.SaveAsync(product, cancellationToken);
        }

        return product;
    }
}
