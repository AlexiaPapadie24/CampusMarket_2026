using System.Globalization;
using CampusMarket.Api.Common;
using CampusMarket.Api.Domain.ValueObjects;
using FluentAssertions;
using System.Globalization;
using Xunit;
namespace CampusMarket.UnitTests.Domain;

public class MoneyTests
{
    [Theory]
    [InlineData("0", "0")]
    [InlineData("100", "100")]
    [InlineData("100.456", "100.46")]
    [InlineData("10.005", "10.01")]   // midpoint rounds away from zero
    [InlineData("1000000", "1000000")]
    public void Create_AcceptsValidAmounts_RoundedToTwoDecimals(string input, string expected)
    {
        var result = Money.Create(decimal.Parse(input, CultureInfo.InvariantCulture));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Amount).Should().Be(decimal.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("-0.01")]
    public void Given_Money_When_Creating_Then_RejectsNegativeAmounts(string input)
        => ResultAssert.Failed(Money.Create(decimal.Parse(input, CultureInfo.InvariantCulture)), ErrorType.Validation, "Money.Negative");

    [Fact]
    public void Given_Money_When_Creating_Then_RejectsAmountsAboveTheLimit()
        => ResultAssert.Failed(Money.Create(1_000_000.01m), ErrorType.Validation, "Money.TooLarge");

    [Fact]
    public void Given_Money_When_Executing_Then_AreEqual()
        => (Money.Create(100.00m).Value).Should().Be(Money.Create(100m).Value);

    [Fact]
    public void Given_Money_When_ComparingValues_Then_EqualsCreatedZero()
        => (Money.Create(0m).Value).Should().Be(Money.Zero);

    [Fact]
    public void Given_Money_When_Formatting_Then_FormatsWithTwoDecimals()
        => (Money.Create(100.5m).Value.ToString()).Should().MatchRegex(@"^100[.,]50$");
}
