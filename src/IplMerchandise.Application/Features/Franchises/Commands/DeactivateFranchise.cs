using IplMerchandise.Application.Abstractions.Persistence;

namespace IplMerchandise.Application.Features.Franchises.Commands;

public sealed record DeactivateFranchiseCommand(string FranchiseId);

public sealed class DeactivateFranchiseCommandHandler(
    IFranchiseRepository franchiseRepository)
{
    private readonly IFranchiseRepository _franchiseRepository = franchiseRepository;

    public async Task<bool> Handle(
        DeactivateFranchiseCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.FranchiseId))
            throw new ArgumentException("Franchise ID is required.", nameof(command.FranchiseId));

        var franchise = await _franchiseRepository.GetByIdAsync(
            command.FranchiseId,
            cancellationToken);
        if (franchise is null)
            return false;

        franchise.Deactivate();
        return await _franchiseRepository.UpdateAsync(franchise, cancellationToken);
    }
}
