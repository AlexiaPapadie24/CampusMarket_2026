using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Reservations;
using CampusMarket.Api.Infrastructure;
using FluentAssertions;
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
    public async Task Given_InMemoryReservation_When_Adding_Then_StoresReservation()
    {
        var repository = new InMemoryReservationRepository();
        var (_, reservation) = NewReservation();

        var added = await repository.AddAsync(reservation);

        (added.IsSuccess).Should().BeTrue();
        var stored = await repository.GetByIdAsync(reservation.Id);
        (stored.IsSuccess).Should().BeTrue();
        (stored.Value.Id).Should().Be(reservation.Id);
    }

    [Fact]
    public async Task Given_InMemoryReservation_When_Adding_Then_RejectsDuplicateIdAndNeverOverwrites()
    {
        var repository = new InMemoryReservationRepository();
        var (_, reservation) = NewReservation();
        await repository.AddAsync(reservation);

        var second = await repository.AddAsync(reservation);

        ResultAssert.Failed(second, ErrorType.Conflict, "Reservation.DuplicateId");
    }

    [Fact]
    public async Task Given_InMemoryReservation_When_GettingById_Then_ReturnsNotFoundWhenMissing()
    {
        var repository = new InMemoryReservationRepository();

        var result = await repository.GetByIdAsync(Guid.NewGuid());

        ResultAssert.Failed(result, ErrorType.NotFound, "Reservation.NotFound");
    }

    [Fact]
    public async Task Given_InMemoryReservation_When_GettingActiveReservation_Then_ReturnsActiveReservation()
    {
        var repository = new InMemoryReservationRepository();
        var (listing, reservation) = NewReservation();
        await repository.AddAsync(reservation);

        var result = await repository.GetActiveByListingIdAsync(listing.Id);

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Id).Should().Be(reservation.Id);
    }

    [Fact]
    public async Task Given_InMemoryReservation_When_GettingActiveReservation_Then_IgnoresNonActiveReservation()
    {
        var repository = new InMemoryReservationRepository();
        var (listing, reservation) = NewReservation();
        reservation.Cancel();
        await repository.AddAsync(reservation);

        var result = await repository.GetActiveByListingIdAsync(listing.Id);

        ResultAssert.Failed(result, ErrorType.NotFound, "Reservation.NotFound");
    }

    [Fact]
    public async Task Given_InMemoryReservation_When_GettingBuyerReservations_Then_ReturnsOnlyThatBuyersReservations()
    {
        var repository = new InMemoryReservationRepository();
        var buyerId = Guid.NewGuid();
        var (_, mine) = NewReservation(buyerId);
        var (_, other) = NewReservation(Guid.NewGuid());
        await repository.AddAsync(mine);
        await repository.AddAsync(other);

        var result = await repository.GetByBuyerIdAsync(buyerId);

        (result).Should().ContainSingle();
        (result[0].Id).Should().Be(mine.Id);
    }

    [Fact]
    public async Task Given_InMemoryReservation_When_GettingAll_Then_ReturnsSnapshotOfEveryReservation()
    {
        var repository = new InMemoryReservationRepository();
        var (_, first) = NewReservation();
        await repository.AddAsync(first);
        var before = await repository.GetAllAsync();

        var (_, second) = NewReservation();
        await repository.AddAsync(second);

        (before).Should().ContainSingle();
        ((await repository.GetAllAsync()).Count).Should().Be(2);
    }

    [Fact]
    public async Task Given_InMemoryReservation_When_Updating_Then_ReplacesExistingReservation()
    {
        var repository = new InMemoryReservationRepository();
        var (_, reservation) = NewReservation();
        await repository.AddAsync(reservation);
        reservation.Cancel();

        var updated = await repository.UpdateAsync(reservation);

        (updated.IsSuccess).Should().BeTrue();
        var stored = await repository.GetByIdAsync(reservation.Id);
        (stored.Value.Status).Should().Be(ReservationStatus.Cancelled);
    }

    [Fact]
    public async Task Given_InMemoryReservation_When_Updating_Then_ReturnsNotFoundWhenMissing()
    {
        var repository = new InMemoryReservationRepository();
        var (_, reservation) = NewReservation();

        var result = await repository.UpdateAsync(reservation);

        ResultAssert.Failed(result, ErrorType.NotFound, "Reservation.NotFound");
    }

    [Fact]
    public async Task Given_InMemoryReservation_When_Deleting_Then_RemovesReservationAndReturnsFalseWhenMissing()
    {
        var repository = new InMemoryReservationRepository();
        var (_, reservation) = NewReservation();
        await repository.AddAsync(reservation);

        (await repository.DeleteAsync(reservation.Id)).Should().BeTrue();
        (await repository.DeleteAsync(reservation.Id)).Should().BeFalse();
    }
}
