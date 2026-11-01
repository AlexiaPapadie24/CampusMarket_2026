using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Domain.Reservations;
using CampusMarket.Api.Features.Reservations.ReserveListing;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Features.Reservations;

public class ReserveListingHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly InMemoryListingRepository _listings = new();
    private readonly InMemoryMemberRepository _members = new();
    private readonly InMemoryReservationRepository _reservations = new();

    private ReserveListingHandler Handler(
        TimeProvider? clock = null,
        IListingRepository? listings = null,
        IMemberRepository? members = null,
        IReservationRepository? reservations = null,
        IUnitOfWork? unitOfWork = null)
        => new(
            listings ?? _listings,
            members ?? _members,
            reservations ?? _reservations,
            unitOfWork ?? new InMemoryUnitOfWork(),
            clock ?? new FixedTimeProvider(Now));

    private async Task<Member> AddBuyerAsync(string email = "buyer@campus.edu")
    {
        var buyer = TestData.NewMember("Buyer", email);
        await _members.AddAsync(buyer);
        return buyer;
    }

    private async Task<Listing> AddActiveListingAsync(Guid sellerId)
    {
        var listing = TestData.Draft(sellerId);
        listing.Publish();
        await _listings.AddAsync(listing);
        return listing;
    }

    private async Task<Listing> AddReservedListingAsync(Guid sellerId, Guid buyerId, DateTimeOffset now)
    {
        var listing = await AddActiveListingAsync(sellerId);
        var reservation = listing.Reserve(buyerId, now).Value;
        await _reservations.AddAsync(reservation);
        return listing;
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReservesActiveListingAndStoresBothSides()
    {
        var buyer = await AddBuyerAsync();
        var listing = await AddActiveListingAsync(Guid.NewGuid());

        var result = await Handler().HandleAsync(
            new ReserveListingCommand(listing.Id, buyer.Id));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.ListingId).Should().Be(listing.Id);
        (result.Value.BuyerId).Should().Be(buyer.Id);
        (result.Value.Status).Should().Be(ReservationStatus.Active);
        (result.Value.CreatedAt).Should().Be(Now);
        (result.Value.ExpiresAt).Should().Be(Now.AddHours(Reservation.LifetimeHours));

        var storedListing = await _listings.GetByIdAsync(listing.Id);
        (storedListing.Value.Status).Should().Be(ListingStatus.Reserved);

        var storedReservation = await _reservations.GetByIdAsync(result.Value.Id);
        (storedReservation.IsSuccess).Should().BeTrue();
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReturnsNotFoundWhenBuyerDoesNotExist()
    {
        var listing = await AddActiveListingAsync(Guid.NewGuid());

        var result = await Handler().HandleAsync(
            new ReserveListingCommand(listing.Id, Guid.NewGuid()));

        ResultAssert.Failed(result, ErrorType.NotFound, "Member.NotFound");
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReturnsNotFoundWhenListingDoesNotExist()
    {
        var buyer = await AddBuyerAsync();

        var result = await Handler().HandleAsync(
            new ReserveListingCommand(Guid.NewGuid(), buyer.Id));

        ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ExpiresOldReservationAndReservesAgainWhenHoldHasExpired()
    {
        var oldBuyer = await AddBuyerAsync("old@campus.edu");
        var newBuyer = await AddBuyerAsync("new@campus.edu");
        var listing = await AddReservedListingAsync(Guid.NewGuid(), oldBuyer.Id, Now);
        var oldReservationId = listing.CurrentReservation!.Id;
        var later = Now.AddHours(Reservation.LifetimeHours + 1);

        var result = await Handler(clock: new FixedTimeProvider(later))
            .HandleAsync(new ReserveListingCommand(listing.Id, newBuyer.Id));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.BuyerId).Should().Be(newBuyer.Id);

        var oldReservation = await _reservations.GetByIdAsync(oldReservationId);
        (oldReservation.Value.Status).Should().Be(ReservationStatus.Expired);

        var storedListing = await _listings.GetByIdAsync(listing.Id);
        (storedListing.Value.Status).Should().Be(ListingStatus.Reserved);
        (storedListing.Value.CurrentReservation!.BuyerId).Should().Be(newBuyer.Id);
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ExpiresOldHoldEvenWhenTheBuyerReachesTheLimit()
    {
        var oldBuyer = await AddBuyerAsync("old@campus.edu");
        var buyer = await AddBuyerAsync("busy@campus.edu");
        var later = Now.AddHours(Reservation.LifetimeHours + 1);

        for (var i = 0; i < 3; i++)
            await AddReservedListingAsync(Guid.NewGuid(), buyer.Id, later);

        var target = await AddReservedListingAsync(Guid.NewGuid(), oldBuyer.Id, Now);
        var oldReservationId = target.CurrentReservation!.Id;

        var result = await Handler(clock: new FixedTimeProvider(later))
            .HandleAsync(new ReserveListingCommand(target.Id, buyer.Id));

        ResultAssert.Failed(result, ErrorType.Validation, "Reservation.LimitReached");

        var oldReservation = await _reservations.GetByIdAsync(oldReservationId);
        (oldReservation.Value.Status).Should().Be(ReservationStatus.Expired);

        var storedListing = await _listings.GetByIdAsync(target.Id);
        (storedListing.Value.Status).Should().Be(ListingStatus.Active);
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReturnsRepositoryErrorWhenExpireReservationRejectsTheHold()
    {
        var oldBuyer = await AddBuyerAsync("old@campus.edu");
        var newBuyer = await AddBuyerAsync("new@campus.edu");
        var listing = await AddReservedListingAsync(Guid.NewGuid(), oldBuyer.Id, Now);
        var other = await AddReservedListingAsync(Guid.NewGuid(), oldBuyer.Id, Now);
        var foreignReservation = other.CurrentReservation!;
        var failing = new FailingReservationRepository(_reservations)
        {
            ActiveByListingOverride = foreignReservation
        };

        var result = await Handler(
                clock: new FixedTimeProvider(Now.AddHours(Reservation.LifetimeHours + 1)),
                reservations: failing)
            .HandleAsync(new ReserveListingCommand(listing.Id, newBuyer.Id));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.NotActive");
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReturnsRepositoryErrorWhenReservationCleanupUpdateFails()
    {
        var oldBuyer = await AddBuyerAsync("old@campus.edu");
        var newBuyer = await AddBuyerAsync("new@campus.edu");
        var listing = await AddReservedListingAsync(Guid.NewGuid(), oldBuyer.Id, Now);
        var failing = new FailingReservationRepository(_reservations)
        {
            UpdateError = Error.Conflict("Reservation.ConcurrencyConflict", "stale")
        };

        var result = await Handler(
                clock: new FixedTimeProvider(Now.AddHours(Reservation.LifetimeHours + 1)),
                reservations: failing)
            .HandleAsync(new ReserveListingCommand(listing.Id, newBuyer.Id));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.ConcurrencyConflict");
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReturnsRepositoryErrorWhenListingCleanupUpdateFails()
    {
        var oldBuyer = await AddBuyerAsync("old@campus.edu");
        var newBuyer = await AddBuyerAsync("new@campus.edu");
        var listing = await AddReservedListingAsync(Guid.NewGuid(), oldBuyer.Id, Now);
        var failing = new FailingListingRepository(_listings)
        {
            UpdateError = Error.Conflict("Listing.ConcurrencyConflict", "stale")
        };

        var result = await Handler(
                clock: new FixedTimeProvider(Now.AddHours(Reservation.LifetimeHours + 1)),
                listings: failing)
            .HandleAsync(new ReserveListingCommand(listing.Id, newBuyer.Id));

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.ConcurrencyConflict");
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReturnsSaveErrorWhenCleanupSaveFails()
    {
        var oldBuyer = await AddBuyerAsync("old@campus.edu");
        var newBuyer = await AddBuyerAsync("new@campus.edu");
        var listing = await AddReservedListingAsync(Guid.NewGuid(), oldBuyer.Id, Now);
        var failing = new FailingUnitOfWork(
            Error.Conflict("Persistence.Conflict", "cleanup failed"));

        var result = await Handler(
                clock: new FixedTimeProvider(Now.AddHours(Reservation.LifetimeHours + 1)),
                unitOfWork: failing)
            .HandleAsync(new ReserveListingCommand(listing.Id, newBuyer.Id));

        ResultAssert.Failed(result, ErrorType.Conflict, "Persistence.Conflict");
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReturnsLimitReachedWhenBuyerAlreadyHoldsThreeActiveReservations()
    {
        var buyer = await AddBuyerAsync();
        for (var i = 0; i < 3; i++)
            await AddReservedListingAsync(Guid.NewGuid(), buyer.Id, Now);
        var fourth = await AddActiveListingAsync(Guid.NewGuid());

        var result = await Handler().HandleAsync(
            new ReserveListingCommand(fourth.Id, buyer.Id));

        ResultAssert.Failed(result, ErrorType.Validation, "Reservation.LimitReached");
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReturnsOwnListingWhenBuyerIsTheSeller()
    {
        var seller = await AddBuyerAsync();
        var listing = await AddActiveListingAsync(seller.Id);

        var result = await Handler().HandleAsync(
            new ReserveListingCommand(listing.Id, seller.Id));

        ResultAssert.Failed(result, ErrorType.Validation, "Reservation.OwnListing");
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReturnsSoldWhenListingIsSold()
    {
        var buyer = await AddBuyerAsync();
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Sold);
        await _listings.AddAsync(listing);

        var result = await Handler().HandleAsync(
            new ReserveListingCommand(listing.Id, buyer.Id));

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.Sold");
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReturnsNotAvailableWhenListingIsDraft()
    {
        var buyer = await AddBuyerAsync();
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);

        var result = await Handler().HandleAsync(
            new ReserveListingCommand(listing.Id, buyer.Id));

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.NotAvailable");
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReturnsRepositoryErrorWhenReservationAddFails()
    {
        var buyer = await AddBuyerAsync();
        var listing = await AddActiveListingAsync(Guid.NewGuid());
        var failing = new FailingReservationRepository(_reservations)
        {
            AddError = Error.Conflict("Reservation.DuplicateId", "duplicate")
        };

        var result = await Handler(reservations: failing)
            .HandleAsync(new ReserveListingCommand(listing.Id, buyer.Id));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.DuplicateId");
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReturnsRepositoryErrorWhenListingUpdateFails()
    {
        var buyer = await AddBuyerAsync();
        var listing = await AddActiveListingAsync(Guid.NewGuid());
        var failing = new FailingListingRepository(_listings)
        {
            UpdateError = Error.Conflict("Listing.ConcurrencyConflict", "stale")
        };

        var result = await Handler(listings: failing)
            .HandleAsync(new ReserveListingCommand(listing.Id, buyer.Id));

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.ConcurrencyConflict");
    }

    [Fact]
    public async Task Given_ReserveListing_When_Handling_Then_ReturnsSaveErrorWhenUnitOfWorkFails()
    {
        var buyer = await AddBuyerAsync();
        var listing = await AddActiveListingAsync(Guid.NewGuid());
        var failing = new FailingUnitOfWork(
            Error.Conflict("Persistence.Conflict", "commit failed"));

        var result = await Handler(unitOfWork: failing)
            .HandleAsync(new ReserveListingCommand(listing.Id, buyer.Id));

        ResultAssert.Failed(result, ErrorType.Conflict, "Persistence.Conflict");
    }
}
