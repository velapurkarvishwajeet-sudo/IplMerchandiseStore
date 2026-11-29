using IplMerchandise.Application.Features.Orders.Queries;

namespace IplMerchandise.Application.Tests.Features.Orders;

public sealed class GetCustomerOrdersQueryTests
{
    [Fact]
    public async Task HandlePage_ShouldRejectFromUtcLaterThanToUtc()
    {
        var handler = new GetCustomerOrdersQueryHandler(null!);
        var fromUtc = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        var toUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.HandlePage("customer-1", 20, null, fromUtc, toUtc));
    }
}
