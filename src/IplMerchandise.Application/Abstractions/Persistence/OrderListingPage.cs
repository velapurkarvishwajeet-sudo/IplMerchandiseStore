using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Abstractions.Persistence;

public sealed record OrderListingPage(IReadOnlyList<Order> Items, string? ContinuationToken);
