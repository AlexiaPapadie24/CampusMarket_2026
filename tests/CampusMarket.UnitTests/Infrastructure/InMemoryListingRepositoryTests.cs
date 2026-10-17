using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Infrastructure;
using Xunit;

namespace CampusMarket.UnitTests.Infrastructure;

public class InMemoryListingRepositoryTests
{
    [Fact]
    public async Task AddAsync_RejectsDuplicateId_AndNeverOverwrites()
    {
        var repository = new InMemoryListingRepository();
        var sellerId = Guid.NewGuid();
        var listing = TestData.Draft(sellerId, "Original");
        await repository.AddAsync(listing);

        var duplicate = TestData.Draft(sellerId, "Impostor");
        TestData.WithId(duplicate, listing.Id);

        var result = await repository.AddAsync(duplicate);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("Listing.DuplicateId", result.Error.Code);

        var stored = await repository.GetByIdAsync(listing.Id);
        Assert.Equal("Original", stored.Value.Title);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNotFound_WhenMissing()
    {
        var repository = new InMemoryListingRepository();

        var result = await repository.GetByIdAsync(Guid.NewGuid());

        Assert.False(result.IsSuccess);
        Assert.Equal("Listing.NotFound", result.Error!.Code);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsSnapshot_NotLiveCollection()
    {
        var repository = new InMemoryListingRepository();
        var sellerId = Guid.NewGuid();
        await repository.AddAsync(TestData.Draft(sellerId, "First"));
        await repository.AddAsync(TestData.Draft(sellerId, "Second"));

        var snapshot = await repository.GetAllAsync();
        await repository.AddAsync(TestData.Draft(sellerId, "Third"));

        Assert.Equal(2, snapshot.Count);
        Assert.Equal(3, (await repository.GetAllAsync()).Count);
    }

    [Fact]
    public async Task UpdateAsync_FailsCleanly_WhenIdDoesNotExist()
    {
        var repository = new InMemoryListingRepository();
        var listing = TestData.Draft(Guid.NewGuid());

        var result = await repository.UpdateAsync(listing);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Equal("Listing.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenMissing_AndTrue_WhenRemoved()
    {
        var repository = new InMemoryListingRepository();
        var listing = TestData.Draft(Guid.NewGuid());
        await repository.AddAsync(listing);

        Assert.True(await repository.DeleteAsync(listing.Id));
        Assert.False(await repository.DeleteAsync(listing.Id));
    }

    [Fact]
    public async Task ConcurrentAddAndDelete_DoesNotThrow()
    {
        var repository = new InMemoryListingRepository();
        var sellerId = Guid.NewGuid();
        var listings = Enumerable.Range(0, 500).Select(_ => TestData.Draft(sellerId)).ToList();

        var mixed = new List<Task>();
        mixed.AddRange(listings.Select(l => Task.Run(() => repository.AddAsync(l))));
        mixed.AddRange(listings.Select(l => Task.Run(() => repository.DeleteAsync(l.Id))));

        var exception = await Record.ExceptionAsync(() => Task.WhenAll(mixed));

        Assert.Null(exception);
    }
}
