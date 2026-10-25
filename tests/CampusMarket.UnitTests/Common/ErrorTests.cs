using CampusMarket.Api.Common;
using Xunit;

namespace CampusMarket.UnitTests.Common;

public class ErrorTests
{
    [Fact]
    public void Validation_DefaultsToValidationInvalidCode()
    {
        var error = Error.Validation("Name is required.");

        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal("Validation.Invalid", error.Code);
        Assert.Equal("Name is required.", error.Message);
    }

    [Fact]
    public void Validation_KeepsExplicitCode()
    {
        var error = Error.Validation("Amount is negative.", "Money.Negative");

        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal("Money.Negative", error.Code);
    }

    [Fact]
    public void Forbidden_SetsTypeAndCode()
    {
        var error = Error.Forbidden("Listing.NotOwner", "Only the owner can publish.");

        Assert.Equal(ErrorType.Forbidden, error.Type);
        Assert.Equal("Listing.NotOwner", error.Code);
    }

    [Fact]
    public void NotFound_SetsTypeAndCode()
    {
        var error = Error.NotFound("Listing.NotFound", "Missing.");

        Assert.Equal(ErrorType.NotFound, error.Type);
        Assert.Equal("Listing.NotFound", error.Code);
    }

    [Fact]
    public void Conflict_SetsTypeAndCode()
    {
        var error = Error.Conflict("Listing.NotEditable", "Reserved or sold.");

        Assert.Equal(ErrorType.Conflict, error.Type);
        Assert.Equal("Listing.NotEditable", error.Code);
    }
}
