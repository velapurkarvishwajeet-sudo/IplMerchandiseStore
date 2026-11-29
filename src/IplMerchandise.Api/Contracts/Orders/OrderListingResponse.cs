namespace IplMerchandise.Api.Contracts.Orders;

public sealed record OrderListingResponse(IReadOnlyCollection<OrderResponse> Items, string? ContinuationToken);
