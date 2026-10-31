using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Listings;
using Xunit;

namespace CampusMarket.UnitTests.Features.Listings;

public class ListingValidationTests
{
    private static IReadOnlyList<string> Validate(
        string? title = "Calculus book",
        Category category = Category.Textbooks,
        Condition condition = Condition.Good,
        decimal askingPrice = 100m,
        decimal originalPrice = 200m,
        int ageInMonths = 12)
        => ListingValidation.Validate(title, category, condition, askingPrice, originalPrice, ageInMonths);

    [Fact]
    public void Validate_ReturnsNoErrors_WhenAllFieldsAreValid()
    {
        Assert.Empty(Validate());
    }

    [Fact]
    public void Validate_ReturnsNoErrors_AtTheMaximumLengths()
    {
        Assert.Empty(Validate(
            title: new string('a', ListingValidation.MaxTitleLength),
            ageInMonths: ListingValidation.MaxAgeInMonths));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ab")]
    public void Validate_RejectsInvalidTitle(string? title)
    {
        Assert.Contains(
            $"Title must be between {ListingValidation.MinTitleLength} and {ListingValidation.MaxTitleLength} characters.",
            Validate(title: title));
    }

    [Fact]
    public void Validate_RejectsTitleLongerThanTheLimit()
    {
        var errors = Validate(title: new string('a', ListingValidation.MaxTitleLength + 1));

        Assert.Contains(
            $"Title must be between {ListingValidation.MinTitleLength} and {ListingValidation.MaxTitleLength} characters.",
            errors);
    }

    [Fact]
    public void Validate_RejectsUnknownCategory()
    {
        Assert.Contains("Category is invalid.", Validate(category: (Category)999));
    }

    [Fact]
    public void Validate_RejectsUnknownCondition()
    {
        Assert.Contains("Condition is invalid.", Validate(condition: (Condition)999));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_RejectsNonPositiveAskingPrice(decimal askingPrice)
    {
        Assert.Contains("Asking price must be greater than zero.", Validate(askingPrice: askingPrice));
    }

    [Fact]
    public void Validate_RejectsNonPositiveOriginalPrice()
    {
        Assert.Contains("Original price must be greater than zero.", Validate(originalPrice: 0m));
    }

    [Fact]
    public void Validate_RejectsNegativeAge()
    {
        Assert.Contains(
            $"Age must be between 0 and {ListingValidation.MaxAgeInMonths} months.",
            Validate(ageInMonths: -1));
    }

    [Fact]
    public void Validate_RejectsAgeAboveTheLimit()
    {
        var errors = Validate(ageInMonths: ListingValidation.MaxAgeInMonths + 1);

        Assert.Contains(
            $"Age must be between 0 and {ListingValidation.MaxAgeInMonths} months.",
            errors);
    }

    [Fact]
    public void Validate_ReportsEveryProblem()
    {
        var errors = Validate(
            title: "",
            category: (Category)999,
            condition: (Condition)999,
            askingPrice: -1m,
            originalPrice: 0m,
            ageInMonths: -1);

        Assert.Equal(6, errors.Count);
    }
}
