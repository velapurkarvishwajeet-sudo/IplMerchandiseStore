using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.ShippingRates.Queries;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Tests.Features.ShippingRates.Queries;

public sealed class ListShippingRatesQueryTests
{
    [Fact]
    public async Task HandleAdminPage_ShouldApplyFiltersAndReturnNextCursor()
    {
        var repository = new FakeShippingRateRepository(
        [
            new ShippingRate("TN", 99m, "Tamil Nadu"),
            new ShippingRate("KA", 99m, "Karnataka"),
            new ShippingRate("AP", 99m, "Andhra Pradesh", isActive: false)
        ]);
        var handler = new ListShippingRatesQueryHandler(repository);

        var firstPage = await handler.HandleAdminPage(1, null, null, isActive: true);
        var secondPage = await handler.HandleAdminPage(1, firstPage.ContinuationToken, null, isActive: true);

        Assert.Equal("KA", Assert.Single(firstPage.Items).StateCode);
        Assert.NotNull(firstPage.ContinuationToken);
        Assert.Equal("TN", Assert.Single(secondPage.Items).StateCode);
        Assert.Null(secondPage.ContinuationToken);
    }

    [Fact]
    public async Task HandleAdminPage_ShouldRejectInvalidPageSize()
    {
        var handler = new ListShippingRatesQueryHandler(null!);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            handler.HandleAdminPage(51, null, null, null));
    }

    private sealed class FakeShippingRateRepository(
        IReadOnlyList<ShippingRate> rates) : IShippingRateRepository
    {
        public Task AddAsync(ShippingRate rate, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task SaveAsync(ShippingRate rate, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ShippingRate?> GetByStateCodeAsync(string stateCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(rates.FirstOrDefault(rate => rate.StateCode == stateCode));

        public Task<IReadOnlyList<ShippingRate>> GetAllAsync(
            bool activeOnly = false,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<ShippingRate> result = activeOnly
                ? rates.Where(rate => rate.IsActive).ToArray()
                : rates;
            return Task.FromResult(result);
        }
    }
}
