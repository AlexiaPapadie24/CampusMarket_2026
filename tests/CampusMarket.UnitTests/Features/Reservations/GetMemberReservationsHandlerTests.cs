using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Reservations.GetMemberReservations;
using CampusMarket.Api.Infrastructure;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Reservations;

public class GetMemberReservationsHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly InMemoryListingRepository _listings = new();
    private readonly InMemoryMemberRepository _members = new();
    private readonly InMemoryReservationRepository _reservations = new();

    private GetMemberReservationsHandler Handler() => new(_members, _reservations);

    private async Task<Member> AddMemberAsync(string email)
    {
        var member = TestData.NewMember("Buyer", email);
        await _members.AddAsync(member);
        return member;
    }

    private async Task AddReservationAsync(Guid buyerId)
    {
        var listing = TestData.Draft(Guid.NewGuid());
        listing.Publish();
        await _listings.AddAsync(listing);
        var reservation = listing.Reserve(buyerId, Now).Value;
        await _reservations.AddAsync(reservation);
    }

    [Fact]
    public async Task Given_GetMemberReservations_When_MemberDoesNotExist_Then_FailsWithNotFound()
    {
        var result = await Handler().HandleAsync(Guid.NewGuid());

        ResultAssert.Failed(result, ErrorType.NotFound, "Member.NotFound");
    }

    [Fact]
    public async Task Given_GetMemberReservations_When_MemberHasNone_Then_ReturnsEmptyList()
    {
        var member = await AddMemberAsync("none@campus.edu");

        var result = await Handler().HandleAsync(member.Id);

        (result.IsSuccess).Should().BeTrue();
        (result.Value).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_GetMemberReservations_When_MemberHasReservations_Then_ReturnsOnlyTheirs()
    {
        var member = await AddMemberAsync("mine@campus.edu");
        var other = await AddMemberAsync("other@campus.edu");
        await AddReservationAsync(member.Id);
        await AddReservationAsync(member.Id);
        await AddReservationAsync(other.Id);

        var result = await Handler().HandleAsync(member.Id);

        (result.IsSuccess).Should().BeTrue();
        (result.Value).Should().HaveCount(2);
        (result.Value).Should().OnlyContain(r => r.BuyerId == member.Id);
    }
}
