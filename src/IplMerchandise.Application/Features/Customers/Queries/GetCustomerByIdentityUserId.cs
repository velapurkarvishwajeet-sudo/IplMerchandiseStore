
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Features.Customers.Queries;

/// <summary>
/// Represents a request to retrieve a customer by Identity user identifier.
/// </summary>
public sealed record GetCustomerByIdentityUserIdQuery(string IdentityUserId);

/// <summary>
/// Handles customer profile retrieval by Identity user identifier.
/// </summary>
/// <remarks>
/// Initializes a new instance of the GetCustomerByIdentityUserIdQueryHandler.
/// </remarks>
public sealed class GetCustomerByIdentityUserIdQueryHandler(
    ICustomerRepository customerRepository)
{
    private readonly ICustomerRepository _customerRepository = customerRepository;

    /// <summary>
    /// Retrieves the customer profile associated with an Identity user.
    /// </summary>
    public async Task<Customer?> Handle(GetCustomerByIdentityUserIdQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentException.ThrowIfNullOrWhiteSpace(query.IdentityUserId);

        return await _customerRepository.GetByIdentityUserIdAsync(
            query.IdentityUserId,
            cancellationToken);
    }
}
