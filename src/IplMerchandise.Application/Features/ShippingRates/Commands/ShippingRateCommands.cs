using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Features.ShippingRates.Commands;

/// <summary>Creates a flat shipping rate.</summary>
public sealed record CreateShippingRateCommand(string StateCode, decimal ShippingCharge, string? StateName);

/// <summary>Handles shipping rate creation.</summary>
public sealed class CreateShippingRateCommandHandler(IShippingRateRepository repository)
{
    /// <summary>Creates an active unique state shipping rate.</summary>
    public async Task<string> Handle(CreateShippingRateCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var existing = await repository.GetByStateCodeAsync(command.StateCode, cancellationToken);
        if (existing is not null && existing.IsActive) throw new InvalidOperationException("An active shipping rate already exists for this state.");
        var rate = existing is null ? new ShippingRate(command.StateCode, command.ShippingCharge, command.StateName) : existing;
        if (existing is not null)
        {
            rate.Update(command.ShippingCharge, command.StateName);
            rate.Activate();
        }
        if (existing is null) await repository.AddAsync(rate, cancellationToken); else await repository.SaveAsync(rate, cancellationToken);
        return rate.StateCode;
    }
}

/// <summary>Updates a flat shipping rate.</summary>
public sealed record UpdateShippingRateCommand(string StateCode, decimal ShippingCharge, string? StateName);

/// <summary>Handles shipping rate updates.</summary>
public sealed class UpdateShippingRateCommandHandler(IShippingRateRepository repository)
{
    /// <summary>Updates an existing shipping rate.</summary>
    public async Task Handle(UpdateShippingRateCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var rate = await repository.GetByStateCodeAsync(command.StateCode, cancellationToken) ?? throw new KeyNotFoundException("Shipping rate was not found.");
        rate.Update(command.ShippingCharge, command.StateName);
        await repository.SaveAsync(rate, cancellationToken);
    }
}

/// <summary>Deactivates a flat shipping rate.</summary>
public sealed record DeactivateShippingRateCommand(string StateCode);

/// <summary>Handles shipping rate deactivation.</summary>
public sealed class DeactivateShippingRateCommandHandler(IShippingRateRepository repository)
{
    /// <summary>Deactivates an existing shipping rate.</summary>
    public async Task Handle(DeactivateShippingRateCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var rate = await repository.GetByStateCodeAsync(command.StateCode, cancellationToken) ?? throw new KeyNotFoundException("Shipping rate was not found.");
        rate.Deactivate();
        await repository.SaveAsync(rate, cancellationToken);
    }
}
