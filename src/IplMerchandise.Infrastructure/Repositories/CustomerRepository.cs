using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using Newtonsoft.Json;

namespace IplMerchandise.Infrastructure.Repositories;

/// <summary>
/// Provides Cosmos DB persistence operations for customer profiles.
/// </summary>
public sealed class CustomerRepository : ICustomerRepository
{
    private readonly Container _container;

    /// <summary>
    /// Initializes the customer repository.
    /// </summary>
    public CustomerRepository(CosmosClient cosmosClient, string databaseName)
    {
        ArgumentNullException.ThrowIfNull(cosmosClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        _container = cosmosClient.GetContainer(databaseName, "Customers");
    }

    /// <inheritdoc />
    public async Task<bool> ExistsByIdentityUserIdAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);

        var query = _container
            .GetItemLinqQueryable<CustomerDocument>()
            .Where(customer => customer.IdentityUserId == identityUserId)
            .Take(1)
            .ToFeedIterator();

        while (query.HasMoreResults)
        {
            var response = await query.ReadNextAsync(cancellationToken);

            if (response.Count > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc />
    public async Task AddAsync(
        Customer customer,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(customer);

        var document = ToDocument(customer);

        await _container.CreateItemAsync(
            document,
            new PartitionKey(document.Id),
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Customer?> GetByIdAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);

        try
        {
            var response = await _container.ReadItemAsync<CustomerDocument>(
                customerId,
                new PartitionKey(customerId),
                cancellationToken: cancellationToken);

            return ToDomain(response.Resource);
        }
        catch (CosmosException exception)
            when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<Customer?> GetByIdentityUserIdAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);

        var query = _container
            .GetItemLinqQueryable<CustomerDocument>()
            .Where(customer => customer.IdentityUserId == identityUserId)
            .Take(1)
            .ToFeedIterator();

        while (query.HasMoreResults)
        {
            var response = await query.ReadNextAsync(cancellationToken);
            var document = response.FirstOrDefault();

            if (document is not null)
            {
                return ToDomain(document);
            }
        }

        return null;
    }

    /// <inheritdoc />
    public async Task SaveAsync(
        Customer customer,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(customer);

        var document = ToDocument(customer);

        await _container.UpsertItemAsync(
            document,
            new PartitionKey(document.Id),
            cancellationToken: cancellationToken);
    }

    private static CustomerDocument ToDocument(Customer customer)
    {
        return new CustomerDocument
        {
            Id = customer.Id,
            IdentityUserId = customer.IdentityUserId,
            FullName = customer.FullName,
            PhoneNumber = customer.PhoneNumber,
            CreatedAtUtc = customer.CreatedAtUtc,
            IsActive = customer.IsActive,
            Addresses = [.. customer.Addresses
                .Select(address => new CustomerAddressDocument
                {
                    Id = address.Id,
                    AddressLine1 = address.AddressLine1,
                    AddressLine2 = address.AddressLine2,
                    City = address.City,
                    StateCode = address.StateCode,
                    PostalCode = address.PostalCode,
                    IsDefault = address.IsDefault
                })]
        };
    }

    private static Customer ToDomain(CustomerDocument document)
    {
        var customer = new Customer(
            document.Id,
            document.IdentityUserId,
            document.FullName,
            document.PhoneNumber,
            document.IsActive,
            document.CreatedAtUtc);

        foreach (var address in document.Addresses)
        {
            customer.AddAddress(new CustomerAddress(
                address.Id,
                address.AddressLine1,
                address.AddressLine2,
                address.City,
                address.StateCode,
                address.PostalCode,
                address.IsDefault));
        }

        return customer;
    }

    private sealed class CustomerDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("identityUserId")]
        public string IdentityUserId { get; set; } = string.Empty;

        [JsonProperty("fullName")]
        public string FullName { get; set; } = string.Empty;

        [JsonProperty("phoneNumber")]
        public string? PhoneNumber { get; set; }

        [JsonProperty("createdAtUtc")]
        public DateTime CreatedAtUtc { get; set; }

        [JsonProperty("isActive")]
        public bool IsActive { get; set; }

        [JsonProperty("addresses")]
        public List<CustomerAddressDocument> Addresses { get; set; } = [];
    }

    private sealed class CustomerAddressDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("addressLine1")]
        public string AddressLine1 { get; set; } = string.Empty;

        [JsonProperty("addressLine2")]
        public string? AddressLine2 { get; set; }

        [JsonProperty("city")]
        public string City { get; set; } = string.Empty;

        [JsonProperty("stateCode")]
        public string StateCode { get; set; } = string.Empty;

        [JsonProperty("postalCode")]
        public string PostalCode { get; set; } = string.Empty;

        [JsonProperty("isDefault")]
        public bool IsDefault { get; set; }
    }
}
