using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Reservations;
using CampusMarket.Api.Infrastructure;
using Xunit;

namespace CampusMarket.UnitTests.Infrastructure;

public class InMemoryReservationRepositoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static (Listing Listing, Reservation Reservation) NewReservation(
        Guid? buyerId = null,
        DateTimeOffset? now = null)
    {
        var listing = TestData.Draft(Guid.NewGuid());
        listing.Publish();
        var reservation = listing.Reserve(buyerId ?? Guid.NewGuid(), now ?? Now).Value;
        return (listing, reservation);
    }

    [Fact]
    public async Task AddAsync_StoresReservation()
    {
        var repository = new InMemoryReservationRepository();
        var (_, reservation) = NewReservation();

        var added = await repository.AddAsync(reservation);

        Assert.True(added.IsSuccess);
        var stored = await repository.GetByIdAsync(reservation.Id);
        Assert.True(stored.IsSuccess);
        Assert.Equal(reservation.Id, stored.Value.Id);
    }

    [Fact]
    public async Task AddAsync_RejectsDuplicateId_AndNeverOverwrites()
    {
        var repository = new InMemoryReservationRepository();
        var (_, reservation) = NewReservation();
        await repository.AddAsync(reservation);

        var second = await repository.AddAsync(reservation);

        ResultAssert.Failed(second, ErrorType.Conflict, "Reservation.DuplicateId");
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNotFound_WhenMissing()
    {
        var repository = new InMemoryReservationRepository();

        var result = await repository.GetByIdAsync(Guid.NewGuid());

        ResultAssert.Failed(result, ErrorType.NotFound, "Reservation.NotFound");
    }

    [Fact]
    public async Task GetActiveByListingIdAsync_ReturnsActiveReservation()
    {
        var repository = new InMemoryReservationRepository();
        var (listing, reservation) = NewReservation();
        await repository.AddAsync(reservation);

        var result = await repository.GetActiveByListingIdAsync(listing.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(reservation.Id, result.Value.Id);
    }

    [Fact]
    public async Task GetActiveByListingIdAsync_IgnoresNonActiveReservation()
    {
        var repository = new InMemoryReservationRepository();
        var (listing, reservation) = NewReservation();
        reservation.Cancel();
        await repository.AddAsync(reservation);

        var result = await repository.GetActiveByListingIdAsync(listing.Id);

        ResultAssert.Failed(result, ErrorType.NotFound, "Reservation.NotFound");
    }

    [Fact]
    public async Task GetByBuyerIdAsync_ReturnsOnlyThatBuyersReservations()
    {
        var repository = new InMemoryReservationRepository();
        var buyerId = Guid.NewGuid();
        var (_, mine) = NewReservation(buyerId);
        var (_, other) = NewReservation(Guid.NewGuid());
        await repository.AddAsync(mine);
        await repository.AddAsync(other);

        var result = await repository.GetByBuyerIdAsync(buyerId);

        Assert.Single(result);
        Assert.Equal(mine.Id, result[0].Id);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsSnapshotOfEveryReservation()
    {
        var repository = new InMemoryReservationRepository();
        var (_, first) = NewReservation();
        await repository.AddAsync(first);
        var before = await repository.GetAllAsync();

        var (_, second) = NewReservation();
        await repository.AddAsync(second);

        Assert.Single(before);
        Assert.Equal(2, (await repository.GetAllAsync()).Count);
    }

    [Fact]
    public async Task UpdateAsync_ReplacesExistingReservation()
    {
        var repository = new InMemoryReservationRepository();
        var (_, reservation) = NewReservation();
        await repository.AddAsync(reservation);
        reservation.Cancel();

        var updated = await repository.UpdateAsync(reservation);

        Assert.True(updated.IsSuccess);
        var stored = await repository.GetByIdAsync(reservation.Id);
        Assert.Equal(ReservationStatus.Cancelled, stored.Value.Status);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNotFound_WhenMissing()
    {
        var repository = new InMemoryReservationRepository();
        var (_, reservation) = NewReservation();

        var result = await repository.UpdateAsync(reservation);

        ResultAssert.Failed(result, ErrorType.NotFound, "Reservation.NotFound");
    }

    [Fact]
    public async Task DeleteAsync_RemovesReservation_AndReturnsFalseWhenMissing()
    {
        var repository = new InMemoryReservationRepository();
        var (_, reservation) = NewReservation();
        await repository.AddAsync(reservation);

        Assert.True(await repository.DeleteAsync(reservation.Id));
        Assert.False(await repository.DeleteAsync(reservation.Id));
    }
}
