using CampusMarket.Api.Common;
using CampusMarket.Api.Domain.ValueObjects;
using Xunit;

namespace CampusMarket.UnitTests.Domain;

public class EmailTests
{
    [Fact]
    public void Create_TrimsAndLowercases()
    {
        var result = Email.Create("  Ana@Campus.EDU ");

        Assert.True(result.IsSuccess);
        Assert.Equal("ana@campus.edu", result.Value.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_RejectsEmpty(string? raw)
        => ResultAssert.Failed(Email.Create(raw), ErrorType.Validation, "Email.Empty");

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("a@b")]
    [InlineData("@campus.edu")]
    [InlineData("a b@campus.edu")]
    [InlineData("a@@campus.edu")]
    public void Create_RejectsInvalidFormat(string raw)
        => ResultAssert.Failed(Email.Create(raw), ErrorType.Validation, "Email.Invalid");

    [Fact]
    public void Create_RejectsTooLong()
    {
        var raw = new string('a', 250) + "@x.io"; // 255 characters

        ResultAssert.Failed(Email.Create(raw), ErrorType.Validation, "Email.TooLong");
    }

    [Fact]
    public void TwoEmailsWithTheSameValue_AreEqual_IgnoringCase()
    {
        var first = Email.Create("ana@campus.edu").Value;
        var second = Email.Create("ANA@Campus.edu").Value;

        Assert.Equal(first, second);
    }

    [Fact]
    public void ToString_ReturnsTheNormalizedValue()
        => Assert.Equal("ana@campus.edu", Email.Create("ANA@campus.edu").Value.ToString());
}
