using System.Security.Claims;
using CampusMarket.Api.Common;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Common;

public class ClaimsPrincipalExtensionsTests
{
    [Fact]
    public void Given_NameIdentifierClaim_When_TryGetMemberId_Then_ReturnsTheMemberId()
    {
        var memberId = Guid.NewGuid();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, memberId.ToString())],
            authenticationType: "Test"));

        var found = principal.TryGetMemberId(out var parsed);

        found.Should().BeTrue();
        parsed.Should().Be(memberId);
    }

    [Fact]
    public void Given_NoNameIdentifierClaim_When_TryGetMemberId_Then_ReturnsFalse()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity());

        var found = principal.TryGetMemberId(out var parsed);

        found.Should().BeFalse();
        parsed.Should().Be(Guid.Empty);
    }

    [Fact]
    public void Given_InvalidNameIdentifierClaim_When_TryGetMemberId_Then_ReturnsFalse()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "not-a-guid")],
            authenticationType: "Test"));

        var found = principal.TryGetMemberId(out var parsed);

        found.Should().BeFalse();
        parsed.Should().Be(Guid.Empty);
    }
}
