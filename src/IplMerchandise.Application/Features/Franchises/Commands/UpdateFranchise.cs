using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Features.Franchises.Commands;

public sealed record UpdateFranchiseCommand(
    string FranchiseId,
    string Name,
    string Code,
    string? Description,
    string? LogoUrl,
    bool IsActive);

public sealed class UpdateFranchiseCommandHandler(
    IFranchiseRepository franchiseRepository)
{
    private readonly IFranchiseRepository _franchiseRepository = franchiseRepository;

    public async Task<Franchise?> Handle(
        UpdateFranchiseCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.FranchiseId))
            throw new ArgumentException("Franchise ID is required.", nameof(command.FranchiseId));

        if (string.IsNullOrWhiteSpace(command.Name))
            throw new ArgumentException("Franchise name is required.", nameof(command.Name));

        if (string.IsNullOrWhiteSpace(command.Code))
            throw new ArgumentException("Franchise code is required.", nameof(command.Code));

        var franchise = await _franchiseRepository.GetByIdAsync(
            command.FranchiseId,
            cancellationToken);
        if (franchise is null)
            return null;

        var normalizedCode = command.Code.Trim().ToUpperInvariant();
        var existingFranchises = await _franchiseRepository.GetAllAsync(
            activeOnly: false,
            cancellationToken: cancellationToken);
        if (existingFranchises.Any(existing =>
                existing.Id != franchise.Id &&
                existing.Code.Equals(normalizedCode, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                $"A franchise with code '{normalizedCode}' already exists.");
        }

        franchise.UpdateDetails(
            command.Name,
            normalizedCode,
            command.Description,
            command.LogoUrl,
            command.IsActive);

        var updated = await _franchiseRepository.UpdateAsync(
            franchise,
            cancellationToken);

        return updated ? franchise : null;
    }
}
