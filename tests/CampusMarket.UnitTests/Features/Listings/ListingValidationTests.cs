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
    public void Validate_RequiresTitle(string? title)
    {
        Assert.Contains("Title is required.", Validate(title: title));
    }

    [Fact]
    public void Validate_RejectsTitleLongerThanTheLimit()
    {
        var errors = Validate(title: new string('a', ListingValidation.MaxTitleLength + 1));

        Assert.Contains(
            $"Title must be at most {ListingValidation.MaxTitleLength} characters.",
            errors);
    }

    [Fact]
    public void Validate_RejectsUnknownCategory()
    {
        Assert.Contains("Category is not valid.", Validate(category: (Category)999));
    }

    [Fact]
    public void Validate_RejectsUnknownCondition()
    {
        Assert.Contains("Condition is not valid.", Validate(condition: (Condition)999));
    }

    [Fact]
    public void Validate_RejectsNegativeAskingPrice()
    {
        Assert.Contains("AskingPrice cannot be negative.", Validate(askingPrice: -1m));
    }

    [Fact]
    public void Validate_RejectsNonPositiveOriginalPrice()
    {
        Assert.Contains("OriginalPrice must be greater than zero.", Validate(originalPrice: 0m));
    }

    [Fact]
    public void Validate_RejectsNegativeAge()
    {
        Assert.Contains("AgeInMonths cannot be negative.", Validate(ageInMonths: -1));
    }

    [Fact]
    public void Validate_RejectsAgeAboveTheLimit()
    {
        var errors = Validate(ageInMonths: ListingValidation.MaxAgeInMonths + 1);

        Assert.Contains(
            $"AgeInMonths must be at most {ListingValidation.MaxAgeInMonths}.",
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
