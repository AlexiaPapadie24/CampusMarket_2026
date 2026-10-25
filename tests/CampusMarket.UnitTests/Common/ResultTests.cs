using CampusMarket.Api.Common;
using Xunit;

namespace CampusMarket.UnitTests.Common;

public class ResultTests
{
    [Fact]
    public void Success_HasNoError()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Failure_KeepsTheError()
    {
        var error = Error.Conflict("Test.Conflict", "boom");

        var result = Result.Failure(error);

        Assert.False(result.IsSuccess);
        Assert.Same(error, result.Error);
    }

    [Fact]
    public void Failure_Throws_WhenErrorIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Failure(null!));
    }

    [Fact]
    public void GenericSuccess_ExposesValue()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void GenericFailure_Throws_WhenReadingValue()
    {
        var result = Result<int>.Failure(Error.NotFound("Test.NotFound", "missing"));

        Assert.False(result.IsSuccess);
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }

    [Fact]
    public void GenericFailure_Throws_WhenErrorIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => Result<int>.Failure(null!));
    }
}
