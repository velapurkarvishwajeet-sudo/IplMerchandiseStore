using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.ShippingRates.Commands;
using IplMerchandise.Application.Features.ShippingRates.Queries;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Tests.Features.ShippingRates;

public sealed class ShippingRateApplicationTests
{
    [Fact]
    public async Task Create_Should_AddActiveShippingRate()
    {
        var repository = new FakeShippingRateRepository();
        var handler = new CreateShippingRateCommandHandler(repository);

        var stateCode = await handler.Handle(new CreateShippingRateCommand("MH", 49m, "Maharashtra"));

        Assert.Equal("MH", stateCode);
        Assert.NotNull(repository.AddedRate);
        Assert.True(repository.AddedRate.IsActive);
        Assert.Equal(49m, repository.AddedRate.ShippingCharge);
    }

    [Fact]
    public async Task Create_Should_UpdateAndReactivateExistingInactiveRate()
    {
        var inactiveRate = new ShippingRate("MH", 49m, "Maharashtra", isActive: false);
        var repository = new FakeShippingRateRepository(inactiveRate);

        var result = await new CreateShippingRateCommandHandler(repository)
            .Handle(new CreateShippingRateCommand("MH", 79m, "Maharashtra Updated"));

        Assert.Equal("MH", result);
        Assert.Same(inactiveRate, repository.SavedRate);
        Assert.True(inactiveRate.IsActive);
        Assert.Equal(79m, inactiveRate.ShippingCharge);
    }

    [Fact]
    public async Task Update_Should_UpdateExistingShippingRate()
    {
        var repository = new FakeShippingRateRepository(new ShippingRate("MH", 49m, "Maharashtra"));
        var handler = new UpdateShippingRateCommandHandler(repository);

        await handler.Handle(new UpdateShippingRateCommand("MH", 79m, "Maharashtra Updated"));

        Assert.NotNull(repository.SavedRate);
        Assert.Equal(79m, repository.SavedRate.ShippingCharge);
        Assert.Equal("Maharashtra Updated", repository.SavedRate.StateName);
    }

    [Fact]
    public async Task Deactivate_Should_DeactivateExistingShippingRate()
    {
        var repository = new FakeShippingRateRepository(new ShippingRate("MH", 49m, "Maharashtra"));
        var handler = new DeactivateShippingRateCommandHandler(repository);

        await handler.Handle(new DeactivateShippingRateCommand("MH"));

        Assert.NotNull(repository.SavedRate);
        Assert.False(repository.SavedRate.IsActive);
    }

    [Fact]
    public async Task GetAndList_Should_ReturnShippingRates()
    {
        var rate = new ShippingRate("MH", 49m, "Maharashtra");
        var repository = new FakeShippingRateRepository(rate);

        var getResult = await new GetShippingRateQueryHandler(repository)
            .Handle(new GetShippingRateQuery("MH"));
        var listResult = await new ListShippingRatesQueryHandler(repository)
            .Handle(new ListShippingRatesQuery(true));

        Assert.Same(rate, getResult);
        Assert.Single(listResult);
        Assert.Same(rate, listResult[0]);
    }

    private sealed class FakeShippingRateRepository(ShippingRate? existing = null) : IShippingRateRepository
    {
        public ShippingRate? AddedRate { get; private set; }
        public ShippingRate? SavedRate { get; private set; }

        public Task AddAsync(ShippingRate rate, CancellationToken cancellationToken = default)
        {
            AddedRate = rate;
            return Task.CompletedTask;
        }

        public Task SaveAsync(ShippingRate rate, CancellationToken cancellationToken = default)
        {
            SavedRate = rate;
            return Task.CompletedTask;
        }

        public Task<ShippingRate?> GetByStateCodeAsync(string stateCode, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(existing);
        }

        public Task<IReadOnlyList<ShippingRate>> GetAllAsync(bool activeOnly = false, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<ShippingRate> result = existing is null ? [] : [existing];
            return Task.FromResult(result);
        }
    }
}
