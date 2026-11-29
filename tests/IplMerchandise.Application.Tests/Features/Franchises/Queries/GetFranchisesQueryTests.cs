using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Franchises.Queries;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Tests.Features.Franchises.Queries;

public sealed class GetFranchisesQueryTests
{
    [Fact]
    public async Task Handle_Should_Return_All_Franchises()
    {
        // Arrange
        var franchises = new List<Franchise>
        {
            CreateFranchise("1", "Mumbai Indians", "MI", true),
            CreateFranchise("2", "Chennai Super Kings", "CSK", false)
        };

        var repository = new FakeFranchiseRepository(franchises);
        var handler = new GetFranchisesQueryHandler(repository);

        // Act
        var result = await handler.Handle(new GetFranchisesQuery());

        // Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task Handle_Should_Return_Only_Active_Franchises()
    {
        // Arrange
        var franchises = new List<Franchise>
        {
            CreateFranchise("1", "Mumbai Indians", "MI", true),
            CreateFranchise("2", "Chennai Super Kings", "CSK", false)
        };

        var repository = new FakeFranchiseRepository(franchises);
        var handler = new GetFranchisesQueryHandler(repository);

        // Act
        var result = await handler.Handle(new GetFranchisesQuery(true));

        // Assert
        var franchise = Assert.Single(result);
        Assert.Equal("MI", franchise.Code);
        Assert.True(franchise.IsActive);
    }

    [Fact]
    public async Task Handle_Should_Return_Empty_List_When_No_Franchises_Exist()
    {
        // Arrange
        var repository = new FakeFranchiseRepository([]);
        var handler = new GetFranchisesQueryHandler(repository);

        // Act
        var result = await handler.Handle(new GetFranchisesQuery());

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_Query_Is_Null()
    {
        // Arrange
        var repository = new FakeFranchiseRepository([]);
        var handler = new GetFranchisesQueryHandler(repository);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => handler.Handle(null!));
    }

    private static Franchise CreateFranchise(
        string id,
        string name,
        string code,
        bool isActive)
    {
        return new Franchise(
            id,
            name,
            code,
            null,
            null,
            isActive);
    }

    private sealed class FakeFranchiseRepository(
        IReadOnlyList<Franchise> franchises)
        : IFranchiseRepository
    {
        public Task<bool> ExistsByCodeAsync(
            string code,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                franchises.Any(franchise =>
                    franchise.Code.Equals(
                        code,
                        StringComparison.OrdinalIgnoreCase)));
        }

        public Task<Franchise?> GetByIdAsync(
            string franchiseId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(franchises.FirstOrDefault(
                franchise => franchise.Id == franchiseId));
        }

        public Task AddAsync(
            Franchise franchise,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<bool> UpdateAsync(
            Franchise franchise,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<Franchise>> GetAllAsync(
            bool activeOnly = false,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Franchise> result = activeOnly
                ? [.. franchises.Where(franchise => franchise.IsActive)]
                : franchises.ToList();

            return Task.FromResult(result);
        }
    }
}
