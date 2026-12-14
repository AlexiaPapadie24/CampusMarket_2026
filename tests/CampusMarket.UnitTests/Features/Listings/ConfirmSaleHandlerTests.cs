using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.Reservations;
using CampusMarket.Api.Features.Listings;
using CampusMarket.Api.Features.Listings.ConfirmSale;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Features.Listings;

public class ConfirmSaleHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset AfterExpiry = Now.AddHours(49);

    private readonly InMemoryListingRepository _listings = new();
    private readonly InMemoryReservationRepository _reservations = new();
    private readonly Guid _sellerId = Guid.NewGuid();
    private readonly Guid _buyerId = Guid.NewGuid();

    private ConfirmSaleHandler Handler(
        DateTimeOffset? now = null,
        IListingRepository? listings = null,
        IReservationRepository? reservations = null,
        IUnitOfWork? unitOfWork = null)
        => new(
            listings ?? _listings,
            reservations ?? _reservations,
            unitOfWork ?? new InMemoryUnitOfWork(),
            new FixedTimeProvider(now ?? Now));

    // Active listing reserved at Now; both the listing and the reservation are stored.
    private async Task<(Listing Listing, Reservation Reservation)> AddReservedAsync()
    {
        var listing = TestData.Draft(_sellerId);
        listing.Publish();
        var reservation = listing.Reserve(_buyerId, Now).Value;
        await _listings.AddAsync(listing);
        await _reservations.AddAsync(reservation);
        return (listing, reservation);
    }

    // A reservation that belongs to a different listing (used to make the domain refuse it).
    private static Reservation ForeignReservation(DateTimeOffset reservedAt)
    {
        var other = TestData.Draft(Guid.NewGuid());
        other.Publish();
        return other.Reserve(Guid.NewGuid(), reservedAt).Value;
    }

    [Fact]
    public async Task Given_ReservedListing_When_SellerConfirmsSale_Then_ListingIsSoldAndReservationCompleted()
    {
        var (listing, reservation) = await AddReservedAsync();

        var result = await Handler().HandleAsync(new ConfirmSaleCommand(listing.Id, _sellerId, 80m));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Id).Should().Be(listing.Id);
        (result.Value.Status).Should().Be(ListingStatus.Sold);
        (result.Value.SoldPrice).Should().Be(80m);

        var stored = await _listings.GetByIdAsync(listing.Id);
        (stored.Value.Status).Should().Be(ListingStatus.Sold);
        (stored.Value.SoldPrice!.Amount).Should().Be(80m);

        var storedReservation = await _reservations.GetByIdAsync(reservation.Id);
        (storedReservation.Value.Status).Should().Be(ReservationStatus.Completed);
    }

    [Fact]
    public async Task Given_UnknownListing_When_ConfirmingSale_Then_ReturnsNotFound()
    {
        var result = await Handler().HandleAsync(new ConfirmSaleCommand(Guid.NewGuid(), _sellerId, 80m));

        ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
    }

    [Fact]
    public async Task Given_CallerIsNotTheSeller_When_ConfirmingSale_Then_ReturnsForbidden()
    {
        var (listing, _) = await AddReservedAsync();

        var result = await Handler().HandleAsync(new ConfirmSaleCommand(listing.Id, _buyerId, 80m));

        ResultAssert.Failed(result, ErrorType.Forbidden, "Listing.NotOwner");
        var stored = await _listings.GetByIdAsync(listing.Id);
        (stored.Value.Status).Should().Be(ListingStatus.Reserved);
    }

    [Fact]
    public async Task Given_NegativeSoldPrice_When_ConfirmingSale_Then_ReturnsValidationError()
    {
        var (listing, _) = await AddReservedAsync();

        var result = await Handler().HandleAsync(new ConfirmSaleCommand(listing.Id, _sellerId, -1m));

        ResultAssert.Failed(result, ErrorType.Validation, "Money.Negative");
    }

    [Fact]
    public async Task Given_ZeroSoldPrice_When_ConfirmingSale_Then_ReturnsValidationError()
    {
        var (listing, _) = await AddReservedAsync();

        var result = await Handler().HandleAsync(new ConfirmSaleCommand(listing.Id, _sellerId, 0m));

        ResultAssert.Failed(result, ErrorType.Validation, "Listing.SoldPriceInvalid");
    }

    [Fact]
    public async Task Given_ActiveListingWithoutReservation_When_ConfirmingSale_Then_ReturnsNotReserved()
    {
        var listing = TestData.InStatus(_sellerId, ListingStatus.Active);
        await _listings.AddAsync(listing);

        var result = await Handler().HandleAsync(new ConfirmSaleCommand(listing.Id, _sellerId, 80m));

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.NotReserved");
    }

    [Fact]
    public async Task Given_ExpiredReservation_When_ConfirmingSale_Then_ReleasesListingAndReturnsExpired()
    {
        var (listing, reservation) = await AddReservedAsync();

        var result = await Handler(now: AfterExpiry)
            .HandleAsync(new ConfirmSaleCommand(listing.Id, _sellerId, 80m));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.Expired");

        var stored = await _listings.GetByIdAsync(listing.Id);
        (stored.Value.Status).Should().Be(ListingStatus.Active);
        (stored.Value.SoldPrice).Should().BeNull();

        var storedReservation = await _reservations.GetByIdAsync(reservation.Id);
        (storedReservation.Value.Status).Should().Be(ReservationStatus.Expired);
    }

    [Fact]
    public async Task Given_ActiveReservationOfAnotherListing_When_ConfirmingSale_Then_ReturnsDomainError()
    {
        var (listing, _) = await AddReservedAsync();
        var reservations = new FailingReservationRepository(_reservations)
        {
            ActiveByListingOverride = ForeignReservation(Now)
        };

        var result = await Handler(reservations: reservations)
            .HandleAsync(new ConfirmSaleCommand(listing.Id, _sellerId, 80m));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.NotActive");
    }

    [Fact]
    public async Task Given_ExpiredReservationOfAnotherListing_When_ConfirmingSale_Then_ReturnsDomainError()
    {
        var (listing, _) = await AddReservedAsync();
        var reservations = new FailingReservationRepository(_reservations)
        {
            ActiveByListingOverride = ForeignReservation(Now)
        };

        var result = await Handler(now: AfterExpiry, reservations: reservations)
            .HandleAsync(new ConfirmSaleCommand(listing.Id, _sellerId, 80m));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.NotActive");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_ReservationUpdateFails_When_ConfirmingSale_Then_ReturnsRepositoryError(bool expired)
    {
        var (listing, _) = await AddReservedAsync();
        var reservations = new FailingReservationRepository(_reservations)
        {
            UpdateError = Error.Conflict("Reservation.ConcurrencyConflict", "stale")
        };

        var result = await Handler(now: expired ? AfterExpiry : Now, reservations: reservations)
            .HandleAsync(new ConfirmSaleCommand(listing.Id, _sellerId, 80m));

        ResultAssert.Failed(result, ErrorType.Conflict, "Reservation.ConcurrencyConflict");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_ListingUpdateFails_When_ConfirmingSale_Then_ReturnsRepositoryError(bool expired)
    {
        var (listing, _) = await AddReservedAsync();
        var listings = new FailingListingRepository(_listings)
        {
            UpdateError = Error.Conflict("Listing.ConcurrencyConflict", "stale")
        };

        var result = await Handler(now: expired ? AfterExpiry : Now, listings: listings)
            .HandleAsync(new ConfirmSaleCommand(listing.Id, _sellerId, 80m));

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.ConcurrencyConflict");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_UnitOfWorkFails_When_ConfirmingSale_Then_ReturnsSaveError(bool expired)
    {
        var (listing, _) = await AddReservedAsync();
        var unitOfWork = new FailingUnitOfWork(Error.Conflict("Persistence.Conflict", "commit failed"));

        var result = await Handler(now: expired ? AfterExpiry : Now, unitOfWork: unitOfWork)
            .HandleAsync(new ConfirmSaleCommand(listing.Id, _sellerId, 80m));

        ResultAssert.Failed(result, ErrorType.Conflict, "Persistence.Conflict");
    }

    [Fact]
    public void Given_SoldListing_When_MappingResponse_Then_MapsAllFields()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Sold);

        var response = ListingResponse.FromDomain(listing);

        (response.Id).Should().Be(listing.Id);
        (response.SellerId).Should().Be(listing.SellerId);
        (response.Title).Should().Be(listing.Title);
        (response.Category).Should().Be(listing.Category);
        (response.Condition).Should().Be(listing.Condition);
        (response.AskingPrice).Should().Be(listing.AskingPrice.Amount);
        (response.OriginalPrice).Should().Be(listing.OriginalPrice.Amount);
        (response.AgeInMonths).Should().Be(listing.AgeInMonths);
        (response.Status).Should().Be(ListingStatus.Sold);
        (response.SoldPrice).Should().Be(listing.AskingPrice.Amount);
        (response.Version).Should().Be(listing.Version);
    }
}
