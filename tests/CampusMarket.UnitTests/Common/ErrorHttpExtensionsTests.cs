using CampusMarket.Api.Common;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace CampusMarket.UnitTests.Common;

public class ErrorHttpExtensionsTests
{
    private static int StatusOf(IResult result)
        => Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode!.Value;

    [Theory]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    public void ToHttpResult_MapsErrorTypeToStatus(ErrorType type, int expected)
    {
        var error = new Error(type, "Test.Code", "message");

        Assert.Equal(expected, StatusOf(error.ToHttpResult()));
    }

    [Fact]
    public void ToHttpResult_ReturnsOkWithValue_WhenResultSucceeds()
    {
        var result = Result<int>.Success(42);

        Assert.Equal(StatusCodes.Status200OK, StatusOf(result.ToHttpResult()));
    }

    [Fact]
    public void ToHttpResult_UsesOnSuccessCallback_WhenProvided()
    {
        var result = Result<int>.Success(42);

        var http = result.ToHttpResult(value => Results.Created("/items/42", value));

        Assert.Equal(StatusCodes.Status201Created, StatusOf(http));
    }

    [Fact]
    public void ToHttpResult_MapsFailure_WhenResultFails()
    {
        var result = Result<int>.Failure(Error.Conflict("Test.Conflict", "boom"));

        Assert.Equal(StatusCodes.Status409Conflict, StatusOf(result.ToHttpResult()));
    }

    [Fact]
    public void ToHttpResult_DefaultsToBadRequest_ForUnknownErrorType()
    {
        var error = new Error((ErrorType)99, "Test.Unknown", "unknown");

        Assert.Equal(StatusCodes.Status400BadRequest, StatusOf(error.ToHttpResult()));
    }
}
