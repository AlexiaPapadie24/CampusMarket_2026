using System.Security.Claims;
using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Offers;
using CampusMarket.Api.Features.Offers.GetMyOffers;
using CampusMarket.Api.Features.Offers.MakeOffer;
using CampusMarket.Api.Features.Offers.RespondToOffer;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace CampusMarket.UnitTests.Features.Offers;

/// <summary>
/// The offer endpoints called directly with a stub handler: the member always comes from the
/// signed-in user (401 without one), and each answer sends the right command.
/// </summary>
public class OfferEndpointsTests
{
    private static readonly Guid OfferId = Guid.NewGuid();
    private static readonly Guid MemberId = Guid.NewGuid();
    private static readonly OfferResponse SampleOffer = new(
        OfferId, Guid.NewGuid(), MemberId, Guid.NewGuid(), 70m, null, OfferStatus.Pending, null, null,
        DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);

    [Fact]
    public async Task Given_NoSignedInUser_When_CallingAnyOfferEndpoint_Then_ReturnsUnauthorized()
    {
        var make = new StubHandler<MakeOfferCommand>();
        var respond = new StubHandler<RespondToOfferCommand>();
        var anonymous = new DefaultHttpContext();

        var results = new[]
        {
            await MakeOfferEndpoint.HandleAsync(OfferId, new MakeOfferRequest(70m), anonymous, make, default),
            await RespondToOfferEndpoints.AcceptAsync(OfferId, anonymous, respond, default),
            await RespondToOfferEndpoints.RejectAsync(OfferId, anonymous, respond, default),
            await RespondToOfferEndpoints.CounterAsync(OfferId, new CounterOfferRequest(85m), anonymous, respond, default),
            await GetMyOffersEndpoint.HandleAsync(anonymous, new StubQueryHandler(), default)
        };

        results.Select(StatusOf).Should().OnlyContain(status => status == StatusCodes.Status401Unauthorized);
        make.Received.Should().BeNull();
        respond.Received.Should().BeNull();
    }

    [Fact]
    public async Task Given_SignedInBuyer_When_MakingAnOffer_Then_Returns201WithTheBuyerFromTheCookie()
    {
        var handler = new StubHandler<MakeOfferCommand>();

        var result = await MakeOfferEndpoint.HandleAsync(OfferId, new MakeOfferRequest(70m), SignedIn(), handler, default);

        StatusOf(result).Should().Be(StatusCodes.Status201Created);
        handler.Received.Should().Be(new MakeOfferCommand(OfferId, MemberId, 70m));
    }

    [Fact]
    public async Task Given_SignedInMember_When_Answering_Then_SendsTheMatchingAnswer()
    {
        var handler = new StubHandler<RespondToOfferCommand>();

        await RespondToOfferEndpoints.AcceptAsync(OfferId, SignedIn(), handler, default);
        handler.Received.Should().Be(new RespondToOfferCommand(OfferId, MemberId, OfferAnswer.Accept));

        await RespondToOfferEndpoints.RejectAsync(OfferId, SignedIn(), handler, default);
        handler.Received.Should().Be(new RespondToOfferCommand(OfferId, MemberId, OfferAnswer.Reject));

        var result = await RespondToOfferEndpoints.CounterAsync(OfferId, new CounterOfferRequest(85m), SignedIn(), handler, default);
        handler.Received.Should().Be(new RespondToOfferCommand(OfferId, MemberId, OfferAnswer.Counter, 85m));
        StatusOf(result).Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task Given_SignedInMember_When_GettingMyOffers_Then_ReturnsOk()
    {
        var result = await GetMyOffersEndpoint.HandleAsync(SignedIn(), new StubQueryHandler(), default);

        StatusOf(result).Should().Be(StatusCodes.Status200OK);
    }

    private static DefaultHttpContext SignedIn() => new()
    {
        User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, MemberId.ToString())],
            authenticationType: "Test"))
    };

    private static int? StatusOf(IResult result) => ((IStatusCodeHttpResult)result).StatusCode;

    private sealed class StubHandler<TCommand> : ICommandHandler<TCommand, OfferResponse>
        where TCommand : class
    {
        public TCommand? Received { get; private set; }

        public Task<Result<OfferResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken = default)
        {
            Received = command;
            return Task.FromResult(Result<OfferResponse>.Success(SampleOffer));
        }
    }

    private sealed class StubQueryHandler : IQueryHandler<GetMyOffersQuery, IReadOnlyList<OfferResponse>>
    {
        public Task<Result<IReadOnlyList<OfferResponse>>> HandleAsync(GetMyOffersQuery query, CancellationToken cancellationToken = default)
            => Task.FromResult(Result<IReadOnlyList<OfferResponse>>.Success([SampleOffer]));
    }
}
