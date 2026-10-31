using CampusMarket.Api.Common;
using Xunit;

namespace CampusMarket.UnitTests.Common;

public class ApiRoutesTests
{
    [Fact]
    public void Prefix_IsTheVersionedApiRoot()
    {
        Assert.Equal("v1", ApiRoutes.Version);
        Assert.Equal("/api/v1", ApiRoutes.Prefix);
    }

    [Fact]
    public void For_AppendsThePathToTheVersionedRoot()
    {
        Assert.Equal("/api/v1/listings", ApiRoutes.For("/listings"));
        Assert.Equal("/api/v1/members/42", ApiRoutes.For("/members/42"));
    }
}
