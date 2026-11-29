using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Features.Franchises.Commands;

/// <summary>
/// Represents a request to create a new IPL franchise.
/// </summary>
public sealed record CreateFranchiseCommand(string Name, string Code, string? Description, string? LogoUrl, bool IsActive);

/// <summary>
/// Handles requests to create a new IPL franchise.
/// </summary>
/// <remarks>
/// Initializes a new instance of the CreateFranchiseCommandHandler.
/// </remarks>
public sealed class CreateFranchiseCommandHandler(
    IFranchiseRepository franchiseRepository)
{
    private readonly IFranchiseRepository _franchiseRepository = franchiseRepository;

    /// <summary>
    /// Creates and persists a new franchise.
    /// </summary>
    public async Task<string> Handle(CreateFranchiseCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.Name))
            throw new ArgumentException("Franchise name is required.", nameof(command.Name));

        if (string.IsNullOrWhiteSpace(command.Code))
            throw new ArgumentException("Franchise code is required.", nameof(command.Code));

        var normalizedCode = command.Code.Trim().ToUpperInvariant();

        var codeExists = await _franchiseRepository.ExistsByCodeAsync(
            normalizedCode,
            cancellationToken);

        if (codeExists)
            throw new InvalidOperationException(
                $"A franchise with code '{normalizedCode}' already exists.");

        var franchise = new Franchise(
            Guid.NewGuid().ToString(),
            command.Name,
            normalizedCode,
            command.Description,
            command.LogoUrl,
            command.IsActive);

        await _franchiseRepository.AddAsync(
            franchise,
            cancellationToken);

        return franchise.Id;
    }
}
