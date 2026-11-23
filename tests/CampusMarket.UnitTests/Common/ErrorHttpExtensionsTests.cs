using CampusMarket.Api.Common;
using Microsoft.AspNetCore.Http;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Common;

public class ErrorHttpExtensionsTests
{
    private static int StatusOf(IResult result)
        => (result).Should().BeAssignableTo<IStatusCodeHttpResult>().Which.StatusCode!.Value;

    [Theory]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.Unauthorized, StatusCodes.Status401Unauthorized)]
    [InlineData(ErrorType.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorType.Unavailable, StatusCodes.Status503ServiceUnavailable)]
    public void Given_ErrorHttpExtensions_When_Executing_Then_MapsErrorTypeToStatus(ErrorType type, int expected)
    {
        var error = new Error(type, "Test.Code", "message");

        (StatusOf(error.ToHttpResult())).Should().Be(expected);
    }

    [Fact]
    public void Given_ErrorHttpExtensions_When_Executing_Then_ReturnsOkWithValueWhenResultSucceeds()
    {
        var result = Result<int>.Success(42);

        (StatusOf(result.ToHttpResult())).Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public void Given_ErrorHttpExtensions_When_Executing_Then_UsesOnSuccessCallbackWhenProvided()
    {
        var result = Result<int>.Success(42);

        var http = result.ToHttpResult(value => Results.Created("/items/42", value));

        (StatusOf(http)).Should().Be(StatusCodes.Status201Created);
    }

    [Fact]
    public void Given_ErrorHttpExtensions_When_Executing_Then_MapsFailureWhenResultFails()
    {
        var result = Result<int>.Failure(Error.Conflict("Test.Conflict", "boom"));

        (StatusOf(result.ToHttpResult())).Should().Be(StatusCodes.Status409Conflict);
    }

    [Fact]
    public void Given_ErrorHttpExtensions_When_Executing_Then_DefaultsToBadRequestForUnknownErrorType()
    {
        var error = new Error((ErrorType)99, "Test.Unknown", "unknown");

        (StatusOf(error.ToHttpResult())).Should().Be(StatusCodes.Status400BadRequest);
    }
}
