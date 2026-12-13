using System.Security.Claims;
using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Listings;
using CampusMarket.Api.Features.Listings.ConfirmSale;
using CampusMarket.Api.Features.Listings.PublishListing;
using CampusMarket.Api.Features.Listings.UnpublishListing;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace CampusMarket.UnitTests.Features.Listings;

/// <summary>
/// The seller endpoints (publish, unpublish, confirm sale) called directly, with a stub handler:
/// the seller comes from the signed-in user, and every handler error maps to the right HTTP status.
/// </summary>
public class SellerEndpointsTests
{
    private static readonly Guid ListingId = Guid.NewGuid();
    private static readonly Guid SellerId = Guid.NewGuid();

    // ---------- No signed-in user -> 401, the handler is never called ----------

    [Fact]
    public async Task Given_NoSignedInUser_When_Publishing_Then_ReturnsUnauthorizedWithoutCallingTheHandler()
    {
        var handler = new StubHandler<PublishListingCommand, ListingResponse>(Success());

        var result = await PublishListingEndpoint.HandleAsync(ListingId, new DefaultHttpContext(), handler, default);

        result.Result.Should().BeOfType<UnauthorizedHttpResult>();
        handler.Received.Should().BeNull();
    }

    [Fact]
    public async Task Given_NoSignedInUser_When_Unpublishing_Then_ReturnsUnauthorizedWithoutCallingTheHandler()
    {
        var handler = new StubHandler<UnpublishListingCommand, UnpublishListingResponse>(
            Result<UnpublishListingResponse>.Success(new UnpublishListingResponse(ListingId, ListingStatus.Draft, 3)));

        var result = await UnpublishListingEndpoint.HandleAsync(ListingId, new DefaultHttpContext(), handler, default);

        result.Result.Should().BeOfType<UnauthorizedHttpResult>();
        handler.Received.Should().BeNull();
    }

    [Fact]
    public async Task Given_NoSignedInUser_When_ConfirmingSale_Then_ReturnsUnauthorizedWithoutCallingTheHandler()
    {
        var handler = new StubHandler<ConfirmSaleCommand, ListingResponse>(Success());

        var result = await ConfirmSaleEndpoint.HandleAsync(
            ListingId, new ConfirmSaleRequest(10m), new DefaultHttpContext(), handler, default);

        result.Result.Should().BeOfType<UnauthorizedHttpResult>();
        handler.Received.Should().BeNull();
    }

    // ---------- Signed-in seller -> the command carries the seller from the cookie ----------

    [Fact]
    public async Task Given_SignedInSeller_When_ConfirmingSale_Then_SendsTheSellerFromTheCookieAndReturnsOk()
    {
        var handler = new StubHandler<ConfirmSaleCommand, ListingResponse>(Success());

        var result = await ConfirmSaleEndpoint.HandleAsync(
            ListingId, new ConfirmSaleRequest(15.5m), SignedIn(SellerId), handler, default);

        StatusOf(result.Result).Should().Be(StatusCodes.Status200OK);
        handler.Received.Should().Be(new ConfirmSaleCommand(ListingId, SellerId, 15.5m));
    }

    // ---------- Every handler error -> its HTTP status ----------

    [Theory]
    [InlineData(ErrorType.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    public async Task Given_HandlerError_When_Publishing_Then_MapsToTheMatchingStatus(ErrorType errorType, int expectedStatus)
    {
        var handler = new StubHandler<PublishListingCommand, ListingResponse>(Result<ListingResponse>.Failure(ErrorOf(errorType)));

        var result = await PublishListingEndpoint.HandleAsync(ListingId, SignedIn(SellerId), handler, default);

        StatusOf(result.Result).Should().Be(expectedStatus);
        handler.Received.Should().Be(new PublishListingCommand(ListingId, SellerId));
    }

    [Theory]
    [InlineData(ErrorType.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    public async Task Given_HandlerError_When_Unpublishing_Then_MapsToTheMatchingStatus(ErrorType errorType, int expectedStatus)
    {
        var handler = new StubHandler<UnpublishListingCommand, UnpublishListingResponse>(
            Result<UnpublishListingResponse>.Failure(ErrorOf(errorType)));

        var result = await UnpublishListingEndpoint.HandleAsync(ListingId, SignedIn(SellerId), handler, default);

        StatusOf(result.Result).Should().Be(expectedStatus);
        handler.Received.Should().Be(new UnpublishListingCommand(ListingId, SellerId));
    }

    [Theory]
    [InlineData(ErrorType.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    public async Task Given_HandlerError_When_ConfirmingSale_Then_MapsToTheMatchingStatus(ErrorType errorType, int expectedStatus)
    {
        var handler = new StubHandler<ConfirmSaleCommand, ListingResponse>(Result<ListingResponse>.Failure(ErrorOf(errorType)));

        var result = await ConfirmSaleEndpoint.HandleAsync(
            ListingId, new ConfirmSaleRequest(10m), SignedIn(SellerId), handler, default);

        StatusOf(result.Result).Should().Be(expectedStatus);
    }

    // The theories get only an ErrorType (serializable, so Test Explorer shows every row); the Error is built here.
    private static Error ErrorOf(ErrorType type) => type switch
    {
        ErrorType.Forbidden => Error.Forbidden("Listing.NotOwner", "Not the owner."),
        ErrorType.NotFound => Error.NotFound("Listing.NotFound", "No such listing."),
        ErrorType.Conflict => Error.Conflict("Listing.ConcurrencyConflict", "Changed meanwhile."),
        _ => Error.Validation("Invalid request.", "Listing.Invalid")
    };

    // ---------- Helpers ----------

    private static Result<ListingResponse> Success() =>
        Result<ListingResponse>.Success(ListingResponse.FromDomain(TestData.InStatus(SellerId, ListingStatus.Active)));

    private static DefaultHttpContext SignedIn(Guid memberId) => new()
    {
        User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, memberId.ToString())],
            authenticationType: "Test"))
    };

    private static int? StatusOf(IResult result) => ((IStatusCodeHttpResult)result).StatusCode;

    // Remembers the command it got and answers with a fixed result.
    private sealed class StubHandler<TCommand, TResponse> : ICommandHandler<TCommand, TResponse>
        where TCommand : class
    {
        private readonly Result<TResponse> _answer;

        public StubHandler(Result<TResponse> answer) => _answer = answer;

        public TCommand? Received { get; private set; }

        public Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken = default)
        {
            Received = command;
            return Task.FromResult(_answer);
        }
    }
}
