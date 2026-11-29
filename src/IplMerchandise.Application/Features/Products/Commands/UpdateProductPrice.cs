using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Application.Features.Products.Commands;

/// <summary>Updates the current price of an existing product.</summary>
public sealed record UpdateProductPriceCommand(
    string FranchiseId,
    string ProductId,
    decimal Price,
    string? ChangedBy,
    string ExpectedETag,
    PriceChangeReason ChangeReason = PriceChangeReason.AdministrativeUpdate);

/// <summary>Applies an audited, ETag-protected product price update.</summary>
public sealed class UpdateProductPriceCommandHandler(
    IProductRepository productRepository,
    IPriceAuditRepository priceAuditRepository)
{
    /// <summary>Updates a product price and records the previous and new prices.</summary>
    public async Task<Product> Handle(UpdateProductPriceCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.FranchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.ProductId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.ExpectedETag);

        var product = await productRepository.GetByIdAsync(command.FranchiseId, command.ProductId, cancellationToken)
            ?? throw new KeyNotFoundException("Product was not found in the specified franchise.");
        if (!string.Equals(product.ETag, command.ExpectedETag.Trim('"'), StringComparison.Ordinal))
            throw new StaleWriteException("The product changed after it was read. Reload it and retry with its current ETag.");
        if (!Enum.IsDefined(command.ChangeReason))
            throw new ArgumentOutOfRangeException(nameof(command.ChangeReason));
        var previousPrice = product.Price;
        if (previousPrice == command.Price)
            throw new ArgumentException("The new price must differ from the current product price.", nameof(command.Price));
        product.UpdatePrice(command.Price);
        await productRepository.SaveAsync(product, cancellationToken);
        await priceAuditRepository.AddAsync(
            new PriceAudit(command.FranchiseId, command.ProductId, previousPrice, command.Price,
                command.ChangeReason, changedBy: command.ChangedBy),
            cancellationToken);
        return product;
    }
}
