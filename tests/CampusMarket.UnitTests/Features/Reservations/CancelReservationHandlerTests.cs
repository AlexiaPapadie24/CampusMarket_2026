using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Reservations.CancelReservation;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Reservations;

public class CancelReservationHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly InMemoryListingRepository _listings = new();
    private readonly InMemoryReservationRepository _reservations = new();

    private CancelReservationHandler Handler()
        => new(_listings, _reservations, new InMemoryUnitOfWork());

    private async Task<(Listing Listing, Reservation Reservation, Guid BuyerId)> AddReservedAsync()
    {
        var buyerId = Guid.NewGuid();
        var listing = TestData.Draft(Guid.NewGuid());
        listing.Publish();
        await _listings.AddAsync(listing);
        var reservation = listing.Reserve(buyerId, Now).Value;
        await _reservations.AddAsync(reservation);
        return (listing, reservation, buyerId);
    }

    [Fact]
    public async Task Given_CancelReservation_When_BuyerCancels_Then_ReservationIsCancelledAndListingIsActive()
    {
        var (listing, reservation, buyerId) = await AddReservedAsync();

        var result = await Handler().HandleAsync(new CancelReservationCommand(reservation.Id, buyerId));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Status).Should().Be(ReservationStatus.Cancelled);
        var storedListing = await _listings.GetByIdAsync(listing.Id);
        (storedListing.Value.Status).Should().Be(ListingStatus.Active);
    }

    [Fact]
    public async Task Given_CancelReservation_When_OtherBuyerCancels_Then_FailsWithNotOwner()
    {
        var (listing, reservation, _) = await AddReservedAsync();

        var result = await Handler().HandleAsync(new CancelReservationCommand(reservation.Id, Guid.NewGuid()));

        ResultAssert.Failed(result, ErrorType.Validation, "Reservation.NotOwner");
        var storedListing = await _listings.GetByIdAsync(listing.Id);
        (storedListing.Value.Status).Should().Be(ListingStatus.Reserved);
    }

    [Fact]
    public async Task Given_CancelReservation_When_ReservationDoesNotExist_Then_FailsWithNotFound()
    {
        var result = await Handler().HandleAsync(new CancelReservationCommand(Guid.NewGuid(), Guid.NewGuid()));

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Given_CancelReservation_When_ListingDoesNotExist_Then_FailsWithNotFound()
    {
        var buyerId = Guid.NewGuid();
        var orphan = TestData.Draft(Guid.NewGuid());
        orphan.Publish();
        var reservation = orphan.Reserve(buyerId, Now).Value;
        await _reservations.AddAsync(reservation);

        var result = await Handler().HandleAsync(new CancelReservationCommand(reservation.Id, buyerId));

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Given_CancelReservation_When_CancelledTwice_Then_SecondCallFailsWithNotReserved()
    {
        var (_, reservation, buyerId) = await AddReservedAsync();
        await Handler().HandleAsync(new CancelReservationCommand(reservation.Id, buyerId));

        var second = await Handler().HandleAsync(new CancelReservationCommand(reservation.Id, buyerId));

        ResultAssert.Failed(second, ErrorType.Conflict, "Listing.NotReserved");
    }

    [Fact]
    public async Task CancelReservation_ReturnsError_WhenReservationUpdateFails()
    {
        var (_, reservation, buyerId) = await AddReservedAsync();
        var updateError = Error.Conflict("Reservation.UpdateFailed", "Reservation update failed.");
        var failingReservations = new FailingReservationRepository(_reservations)
        {
            UpdateError = updateError
        };
        var handler = new CancelReservationHandler(_listings, failingReservations, new InMemoryUnitOfWork());

        var result = await handler.HandleAsync(new CancelReservationCommand(reservation.Id, buyerId));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.UpdateFailed");
    }

    [Fact]
    public async Task CancelReservation_ReturnsError_WhenListingUpdateFails()
    {
        var (_, reservation, buyerId) = await AddReservedAsync();
        var updateError = Error.Conflict("Listing.UpdateFailed", "Listing update failed.");
        var failingListings = new FailingListingRepository(_listings)
        {
            UpdateError = updateError
        };
        var handler = new CancelReservationHandler(failingListings, _reservations, new InMemoryUnitOfWork());

        var result = await handler.HandleAsync(new CancelReservationCommand(reservation.Id, buyerId));

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.UpdateFailed");
    }

    [Fact]
    public async Task CancelReservation_ReturnsError_WhenUnitOfWorkFails()
    {
        var (_, reservation, buyerId) = await AddReservedAsync();
        var saveError = Error.Conflict("Persistence.Conflict", "The commit failed.");
        var handler = new CancelReservationHandler(
            _listings,
            _reservations,
            new FailingUnitOfWork(saveError));

        var result = await handler.HandleAsync(new CancelReservationCommand(reservation.Id, buyerId));

        ResultAssert.Failed(result, ErrorType.Conflict, "Persistence.Conflict");
    }
}
