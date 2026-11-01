using CampusMarket.Api.Common;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Common;

public class ApiRoutesTests
{
    [Fact]
    public void Given_ApiRoutes_When_ReadingPrefix_Then_IsTheVersionedApiRoot()
    {
        (ApiRoutes.Version).Should().Be("v1");
        (ApiRoutes.Prefix).Should().Be("/api/v1");
    }

    [Fact]
    public void Given_ApiRoutes_When_BuildingRoute_Then_AppendsThePathToTheVersionedRoot()
    {
        (ApiRoutes.For("/listings")).Should().Be("/api/v1/listings");
        (ApiRoutes.For("/members/42")).Should().Be("/api/v1/members/42");
    }
}
