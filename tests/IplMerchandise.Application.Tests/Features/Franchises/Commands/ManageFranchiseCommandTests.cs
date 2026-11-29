using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Franchises.Commands;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Tests.Features.Franchises.Commands;

public sealed class ManageFranchiseCommandTests
{
    [Fact]
    public async Task Update_Should_Save_Normalized_Details_And_Status()
    {
        var existing = CreateFranchise("franchise-csk", "Chennai Super Kings", "CSK", true);
        var repository = new FakeFranchiseRepository([existing]);
        var handler = new UpdateFranchiseCommandHandler(repository);

        var result = await handler.Handle(new UpdateFranchiseCommand(
            existing.Id,
            " Chennai Super Kings Updated ",
            " csk ",
            " Updated description ",
            null,
            false));

        Assert.NotNull(result);
        Assert.Equal("Chennai Super Kings Updated", result.Name);
        Assert.Equal("CSK", result.Code);
        Assert.Equal("Updated description", result.Description);
        Assert.False(result.IsActive);
        Assert.Same(result, repository.UpdatedFranchise);
    }

    [Fact]
    public async Task Update_Should_Reject_A_Code_Used_By_Another_Franchise()
    {
        var repository = new FakeFranchiseRepository([
            CreateFranchise("franchise-csk", "Chennai Super Kings", "CSK", true),
            CreateFranchise("franchise-mi", "Mumbai Indians", "MI", true),
        ]);
        var handler = new UpdateFranchiseCommandHandler(repository);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new UpdateFranchiseCommand(
                "franchise-csk",
                "Chennai Super Kings",
                "MI",
                null,
                null,
                true)));

        Assert.Null(repository.UpdatedFranchise);
    }

    [Fact]
    public async Task Deactivate_Should_Preserve_The_Franchise_And_Mark_It_Inactive()
    {
        var franchise = CreateFranchise("franchise-csk", "Chennai Super Kings", "CSK", true);
        var repository = new FakeFranchiseRepository([franchise]);
        var handler = new DeactivateFranchiseCommandHandler(repository);

        var result = await handler.Handle(new DeactivateFranchiseCommand(franchise.Id));

        Assert.True(result);
        Assert.False(franchise.IsActive);
        Assert.Same(franchise, repository.UpdatedFranchise);
    }

    [Fact]
    public async Task Deactivate_Should_Return_False_When_Franchise_Does_Not_Exist()
    {
        var repository = new FakeFranchiseRepository([]);
        var handler = new DeactivateFranchiseCommandHandler(repository);

        var result = await handler.Handle(new DeactivateFranchiseCommand("missing"));

        Assert.False(result);
        Assert.Null(repository.UpdatedFranchise);
    }

    private static Franchise CreateFranchise(
        string id,
        string name,
        string code,
        bool isActive) =>
        new(id, name, code, null, null, isActive);

    private sealed class FakeFranchiseRepository(
        IReadOnlyList<Franchise> franchises) : IFranchiseRepository
    {
        private readonly List<Franchise> _franchises = [.. franchises];

        public Franchise? UpdatedFranchise { get; private set; }

        public Task<bool> ExistsByCodeAsync(
            string code,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_franchises.Any(franchise =>
                franchise.Code.Equals(code, StringComparison.OrdinalIgnoreCase)));

        public Task<Franchise?> GetByIdAsync(
            string franchiseId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_franchises.FirstOrDefault(franchise => franchise.Id == franchiseId));

        public Task AddAsync(
            Franchise franchise,
            CancellationToken cancellationToken = default)
        {
            _franchises.Add(franchise);
            return Task.CompletedTask;
        }

        public Task<bool> UpdateAsync(
            Franchise franchise,
            CancellationToken cancellationToken = default)
        {
            var index = _franchises.FindIndex(item => item.Id == franchise.Id);
            if (index < 0)
                return Task.FromResult(false);

            _franchises[index] = franchise;
            UpdatedFranchise = franchise;
            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<Franchise>> GetAllAsync(
            bool activeOnly = false,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Franchise> result = activeOnly
                ? [.. _franchises.Where(franchise => franchise.IsActive)]
                : _franchises.ToList();
            return Task.FromResult(result);
        }
    }
}
