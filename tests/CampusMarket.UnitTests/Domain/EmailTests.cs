using CampusMarket.Api.Common;
using CampusMarket.Api.Domain.ValueObjects;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Domain;

public class EmailTests
{
    [Fact]
    public void Given_Email_When_Creating_Then_TrimsAndLowercases()
    {
        var result = Email.Create("  Ana@Campus.EDU ");

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Value).Should().Be("ana@campus.edu");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_Email_When_Creating_Then_RejectsEmpty(string? raw)
        => ResultAssert.Failed(Email.Create(raw), ErrorType.Validation, "Email.Empty");

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("a@b")]
    [InlineData("@campus.edu")]
    [InlineData("a b@campus.edu")]
    [InlineData("a@@campus.edu")]
    public void Given_Email_When_Creating_Then_RejectsInvalidFormat(string raw)
        => ResultAssert.Failed(Email.Create(raw), ErrorType.Validation, "Email.Invalid");

    [Fact]
    public void Given_Email_When_Creating_Then_RejectsTooLong()
    {
        var raw = new string('a', 250) + "@x.io"; // 255 characters

        ResultAssert.Failed(Email.Create(raw), ErrorType.Validation, "Email.TooLong");
    }

    [Fact]
    public void Given_Email_When_Executing_Then_AreEqualIgnoringCase()
    {
        var first = Email.Create("ana@campus.edu").Value;
        var second = Email.Create("ANA@Campus.edu").Value;

        (second).Should().Be(first);
    }

    [Fact]
    public void Given_Email_When_Formatting_Then_ReturnsTheNormalizedValue()
        => (Email.Create("ANA@campus.edu").Value.ToString()).Should().Be("ana@campus.edu");
}
