using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Infrastructure;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Infrastructure;

public class InMemoryListingRepositoryTests
{
    [Fact]
    public async Task Given_InMemoryListing_When_Adding_Then_RejectsDuplicateIdAndNeverOverwrites()
    {
        var repository = new InMemoryListingRepository();
        var sellerId = Guid.NewGuid();
        var listing = TestData.Draft(sellerId, "Original");
        await repository.AddAsync(listing);

        var duplicate = TestData.Draft(sellerId, "Impostor");
        TestData.WithId(duplicate, listing.Id);

        var result = await repository.AddAsync(duplicate);

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.Conflict);
        (result.Error.Code).Should().Be("Listing.DuplicateId");

        var stored = await repository.GetByIdAsync(listing.Id);
        (stored.Value.Title).Should().Be("Original");
    }

    [Fact]
    public async Task Given_InMemoryListing_When_GettingById_Then_ReturnsNotFoundWhenMissing()
    {
        var repository = new InMemoryListingRepository();

        var result = await repository.GetByIdAsync(Guid.NewGuid());

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Code).Should().Be("Listing.NotFound");
    }

    [Fact]
    public async Task Given_InMemoryListing_When_GettingAll_Then_ReturnsSnapshotNotLiveCollection()
    {
        var repository = new InMemoryListingRepository();
        var sellerId = Guid.NewGuid();
        await repository.AddAsync(TestData.Draft(sellerId, "First"));
        await repository.AddAsync(TestData.Draft(sellerId, "Second"));

        var snapshot = await repository.GetAllAsync();
        await repository.AddAsync(TestData.Draft(sellerId, "Third"));

        (snapshot.Count).Should().Be(2);
        ((await repository.GetAllAsync()).Count).Should().Be(3);
    }

    [Fact]
    public async Task Given_InMemoryListing_When_Updating_Then_FailsCleanlyWhenIdDoesNotExist()
    {
        var repository = new InMemoryListingRepository();
        var listing = TestData.Draft(Guid.NewGuid());

        var result = await repository.UpdateAsync(listing);

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.NotFound);
        (result.Error.Code).Should().Be("Listing.NotFound");
    }

    [Fact]
    public async Task Given_InMemoryListing_When_Deleting_Then_ReturnsFalseWhenMissingAndTrueWhenRemoved()
    {
        var repository = new InMemoryListingRepository();
        var listing = TestData.Draft(Guid.NewGuid());
        await repository.AddAsync(listing);

        (await repository.DeleteAsync(listing.Id)).Should().BeTrue();
        (await repository.DeleteAsync(listing.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Given_InMemoryListing_When_Executing_Then_DoesNotThrow()
    {
        var repository = new InMemoryListingRepository();
        var sellerId = Guid.NewGuid();
        var listings = Enumerable.Range(0, 500).Select(_ => TestData.Draft(sellerId)).ToList();

        var mixed = new List<Task>();
        mixed.AddRange(listings.Select(l => Task.Run(() => repository.AddAsync(l))));
        mixed.AddRange(listings.Select(l => Task.Run(() => repository.DeleteAsync(l.Id))));

        var exception = await Record.ExceptionAsync(() => Task.WhenAll(mixed));

        (exception).Should().BeNull();
    }
}
