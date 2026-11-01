using CampusMarket.Api.Common;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Common;

public class ResultTests
{
    [Fact]
    public void Given_Result_When_CreatingResult_Then_HasNoError()
    {
        var result = Result.Success();

        (result.IsSuccess).Should().BeTrue();
        (result.Error).Should().BeNull();
    }

    [Fact]
    public void Given_Result_When_CreatingResult_Then_KeepsTheError()
    {
        var error = Error.Conflict("Test.Conflict", "boom");

        var result = Result.Failure(error);

        (result.IsSuccess).Should().BeFalse();
        (result.Error).Should().BeSameAs(error);
    }

    [Fact]
    public void Given_Result_When_CreatingResult_Then_ThrowsWhenErrorIsNull()
    {
        ((Action)(() => Result.Failure(null!))).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Given_Result_When_ReadingResult_Then_ExposesValue()
    {
        var result = Result<int>.Success(42);

        (result.IsSuccess).Should().BeTrue();
        (result.Value).Should().Be(42);
    }

    [Fact]
    public void Given_Result_When_ReadingResult_Then_ThrowsWhenReadingValue()
    {
        var result = Result<int>.Failure(Error.NotFound("Test.NotFound", "missing"));

        (result.IsSuccess).Should().BeFalse();
        ((Action)(() => _ = result.Value)).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Given_Result_When_ReadingResult_Then_ThrowsWhenErrorIsNull()
    {
        ((Action)(() => Result<int>.Failure(null!))).Should().Throw<ArgumentNullException>();
    }
}
