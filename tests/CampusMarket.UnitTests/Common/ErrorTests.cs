using CampusMarket.Api.Common;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Common;

public class ErrorTests
{
    [Fact]
    public void Given_Error_When_Executing_Then_DefaultsToValidationInvalidCode()
    {
        var error = Error.Validation("Name is required.");

        (error.Type).Should().Be(ErrorType.Validation);
        (error.Code).Should().Be("Validation.Invalid");
        (error.Message).Should().Be("Name is required.");
    }

    [Fact]
    public void Given_Error_When_Executing_Then_KeepsExplicitCode()
    {
        var error = Error.Validation("Amount is negative.", "Money.Negative");

        (error.Type).Should().Be(ErrorType.Validation);
        (error.Code).Should().Be("Money.Negative");
    }

    [Fact]
    public void Given_ForbiddenError_When_Creating_Then_SetsTypeAndCode()
    {
        var error = Error.Forbidden("Listing.NotOwner", "Only the owner can publish.");

        (error.Type).Should().Be(ErrorType.Forbidden);
        (error.Code).Should().Be("Listing.NotOwner");
    }

    [Fact]
    public void Given_NotFoundError_When_Creating_Then_SetsTypeAndCode()
    {
        var error = Error.NotFound("Listing.NotFound", "Missing.");

        (error.Type).Should().Be(ErrorType.NotFound);
        (error.Code).Should().Be("Listing.NotFound");
    }

    [Fact]
    public void Given_ConflictError_When_Creating_Then_SetsTypeAndCode()
    {
        var error = Error.Conflict("Listing.NotEditable", "Reserved or sold.");

        (error.Type).Should().Be(ErrorType.Conflict);
        (error.Code).Should().Be("Listing.NotEditable");
    }
}
