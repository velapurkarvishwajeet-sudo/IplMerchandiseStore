using IplMerchandise.Application.Abstractions.Persistence;
using CartEntity = IplMerchandise.Domain.Entities.Cart;

namespace IplMerchandise.Application.Features.Cart.Queries;

/// <summary>
/// Represents a request to retrieve a customer's cart.
/// </summary>
public sealed record GetCartQuery(string CustomerId);

/// <summary>
/// Handles customer cart retrieval queries.
/// </summary>
public sealed class GetCartQueryHandler
{
    private readonly ICartRepository _cartRepository;

    /// <summary>
    /// Initializes a new instance of the GetCartQueryHandler.
    /// </summary>
    public GetCartQueryHandler(
        ICartRepository cartRepository)
    {
        ArgumentNullException.ThrowIfNull(cartRepository);
        _cartRepository = cartRepository;
    }

    /// <summary>
    /// Retrieves the cart belonging to the specified customer.
    /// </summary>
    public Task<CartEntity?> Handle(
        GetCartQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentException.ThrowIfNullOrWhiteSpace(query.CustomerId);

        return _cartRepository.GetByCustomerIdAsync(
            query.CustomerId,
            cancellationToken);
    }
}
