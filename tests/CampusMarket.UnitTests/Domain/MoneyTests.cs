using CampusMarket.Api.Common;
using CampusMarket.Api.Domain.ValueObjects;
using Xunit;

namespace CampusMarket.UnitTests.Domain;

public class MoneyTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, 100)]
    [InlineData(100.456, 100.46)]
    [InlineData(10.005, 10.01)]   // midpoint rounds away from zero
    [InlineData(1000000, 1000000)]
    public void Create_AcceptsValidAmounts_RoundedToTwoDecimals(double input, double expected)
    {
        var result = Money.Create((decimal)input);

        Assert.True(result.IsSuccess);
        Assert.Equal((decimal)expected, result.Value.Amount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void Create_RejectsNegativeAmounts(double input)
        => ResultAssert.Failed(Money.Create((decimal)input), ErrorType.Validation, "Money.Negative");

    [Fact]
    public void Create_RejectsAmountsAboveTheLimit()
        => ResultAssert.Failed(Money.Create(1_000_000.01m), ErrorType.Validation, "Money.TooLarge");

    [Fact]
    public void TwoMoneyValuesWithTheSameAmount_AreEqual()
        => Assert.Equal(Money.Create(100m).Value, Money.Create(100.00m).Value);

    [Fact]
    public void Zero_EqualsCreatedZero()
        => Assert.Equal(Money.Zero, Money.Create(0m).Value);

    [Fact]
    public void ToString_FormatsWithTwoDecimals()
        => Assert.Matches(@"^100[.,]50$", Money.Create(100.5m).Value.ToString());
}
