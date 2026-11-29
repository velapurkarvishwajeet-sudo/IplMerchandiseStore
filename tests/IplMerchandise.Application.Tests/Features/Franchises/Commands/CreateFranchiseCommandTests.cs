using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Franchises.Commands;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Tests.Features.Franchises.Commands;

public sealed class CreateFranchiseCommandTests
{
    [Fact]
    public async Task Handle_Should_Create_Franchise_When_Command_Is_Valid()
    {
        // Arrange
        var repository = new FakeFranchiseRepository();
        var handler = new CreateFranchiseCommandHandler(repository);

        var command = new CreateFranchiseCommand(
            "Mumbai Indians",
            "MI",
            "Mumbai Indians merchandise",
            "https://example.com/mi.png",
            true);

        // Act
        var franchiseId = await handler.Handle(command);

        // Assert
        Assert.False(string.IsNullOrWhiteSpace(franchiseId));
        Assert.NotNull(repository.AddedFranchise);
        Assert.Equal(franchiseId, repository.AddedFranchise.Id);
        Assert.Equal("Mumbai Indians", repository.AddedFranchise.Name);
        Assert.Equal("MI", repository.AddedFranchise.Code);
        Assert.True(repository.AddedFranchise.IsActive);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_Franchise_Code_Already_Exists()
    {
        // Arrange
        var repository = new FakeFranchiseRepository
        {
            CodeExists = true
        };

        var handler = new CreateFranchiseCommandHandler(repository);

        var command = new CreateFranchiseCommand(
            "Mumbai Indians",
            "MI",
            null,
            null,
            true);

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(command));

        // Assert
        Assert.Contains("MI", exception.Message);
        Assert.Null(repository.AddedFranchise);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_Name_Is_Empty()
    {
        // Arrange
        var repository = new FakeFranchiseRepository();
        var handler = new CreateFranchiseCommandHandler(repository);

        var command = new CreateFranchiseCommand(
            " ",
            "MI",
            null,
            null,
            true);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(command));

        Assert.Null(repository.AddedFranchise);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_Code_Is_Empty()
    {
        // Arrange
        var repository = new FakeFranchiseRepository();
        var handler = new CreateFranchiseCommandHandler(repository);

        var command = new CreateFranchiseCommand(
            "Mumbai Indians",
            " ",
            null,
            null,
            true);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(command));

        Assert.Null(repository.AddedFranchise);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_Command_Is_Null()
    {
        // Arrange
        var repository = new FakeFranchiseRepository();
        var handler = new CreateFranchiseCommandHandler(repository);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => handler.Handle(null!));
    }

    [Fact]
    public async Task Handle_Should_Normalize_Franchise_Code_Before_Checking_And_Saving()
    {
        // Arrange
        var repository = new FakeFranchiseRepository();
        var handler = new CreateFranchiseCommandHandler(repository);

        var command = new CreateFranchiseCommand(
            "Mumbai Indians",
            " mi ",
            null,
            null,
            true);

        // Act
        await handler.Handle(command);

        // Assert
        Assert.Equal("MI", repository.CheckedCode);
        Assert.Equal("MI", repository.AddedFranchise?.Code);
    }

    private sealed class FakeFranchiseRepository : IFranchiseRepository
    {
        private readonly List<Franchise> _franchises = [];

        public bool CodeExists { get; init; }

        public string? CheckedCode { get; private set; }

        public Franchise? AddedFranchise { get; private set; }

        public Task<bool> ExistsByCodeAsync(
            string code,
            CancellationToken cancellationToken = default)
        {
            CheckedCode = code;

            var exists = CodeExists ||
                _franchises.Any(franchise =>
                    franchise.Code.Equals(
                        code,
                        StringComparison.OrdinalIgnoreCase));

            return Task.FromResult(exists);
        }

        public Task<Franchise?> GetByIdAsync(
            string franchiseId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_franchises.FirstOrDefault(
                franchise => franchise.Id == franchiseId));
        }

        public Task AddAsync(
            Franchise franchise,
            CancellationToken cancellationToken = default)
        {
            AddedFranchise = franchise;
            _franchises.Add(franchise);

            return Task.CompletedTask;
        }

        public Task<bool> UpdateAsync(
            Franchise franchise,
            CancellationToken cancellationToken = default)
        {
            var existing = _franchises.FindIndex(item => item.Id == franchise.Id);
            if (existing < 0)
                return Task.FromResult(false);

            _franchises[existing] = franchise;
            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<Franchise>> GetAllAsync(
            bool activeOnly = false,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Franchise> franchises = activeOnly
                ? [.. _franchises.Where(franchise => franchise.IsActive)]
                : _franchises.ToList();

            return Task.FromResult(franchises);
        }
    }
}
