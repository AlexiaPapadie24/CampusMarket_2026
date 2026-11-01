using CampusMarket.Api.Common;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests;

/// <summary>Shared assertion for failed <see cref="Result"/> values.</summary>
internal static class ResultAssert
{
    public static void Failed(Result result, ErrorType type, string code)
    {
        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(type);
        (result.Error.Code).Should().Be(code);
    }
}
