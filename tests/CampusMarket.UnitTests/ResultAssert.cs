using CampusMarket.Api.Common;
using Xunit;

namespace CampusMarket.UnitTests;

/// <summary>Shared assertion for failed <see cref="Result"/> values.</summary>
internal static class ResultAssert
{
    public static void Failed(Result result, ErrorType type, string code)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(type, result.Error!.Type);
        Assert.Equal(code, result.Error.Code);
    }
}
