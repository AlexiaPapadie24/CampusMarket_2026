using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Listings;
using FluentAssertions;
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
    public void Given_ListingValidation_When_Validating_Then_ReturnsNoErrorsWhenAllFieldsAreValid()
    {
        (Validate()).Should().BeEmpty();
    }

    [Fact]
    public void Given_ListingValidation_When_Validating_Then_ReturnsNoErrorsAtTheMaximumLengths()
    {
        (Validate(
            title: new string('a', ListingValidation.MaxTitleLength),
            ageInMonths: ListingValidation.MaxAgeInMonths)).Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ab")]
    public void Given_ListingValidation_When_Validating_Then_RejectsInvalidTitle(string? title)
    {
        (Validate(title: title)).Should().Contain($"Title must be between {ListingValidation.MinTitleLength} and {ListingValidation.MaxTitleLength} characters.");
    }

    [Fact]
    public void Given_ListingValidation_When_Validating_Then_RejectsTitleLongerThanTheLimit()
    {
        var errors = Validate(title: new string('a', ListingValidation.MaxTitleLength + 1));

        (errors).Should().Contain($"Title must be between {ListingValidation.MinTitleLength} and {ListingValidation.MaxTitleLength} characters.");
    }

    [Fact]
    public void Given_ListingValidation_When_Validating_Then_RejectsUnknownCategory()
    {
        (Validate(category: (Category)999)).Should().Contain("Category is invalid.");
    }

    [Fact]
    public void Given_ListingValidation_When_Validating_Then_RejectsUnknownCondition()
    {
        (Validate(condition: (Condition)999)).Should().Contain("Condition is invalid.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_ListingValidation_When_Validating_Then_RejectsNonPositiveAskingPrice(decimal askingPrice)
    {
        (Validate(askingPrice: askingPrice)).Should().Contain("Asking price must be greater than zero.");
    }

    [Fact]
    public void Given_ListingValidation_When_Validating_Then_RejectsNonPositiveOriginalPrice()
    {
        (Validate(originalPrice: 0m)).Should().Contain("Original price must be greater than zero.");
    }

    [Fact]
    public void Given_ListingValidation_When_Validating_Then_RejectsNegativeAge()
    {
        (Validate(ageInMonths: -1)).Should().Contain($"Age must be between 0 and {ListingValidation.MaxAgeInMonths} months.");
    }

    [Fact]
    public void Given_ListingValidation_When_Validating_Then_RejectsAgeAboveTheLimit()
    {
        var errors = Validate(ageInMonths: ListingValidation.MaxAgeInMonths + 1);

        (errors).Should().Contain($"Age must be between 0 and {ListingValidation.MaxAgeInMonths} months.");
    }

    [Fact]
    public void Given_ListingValidation_When_Validating_Then_ReportsEveryProblem()
    {
        var errors = Validate(
            title: "",
            category: (Category)999,
            condition: (Condition)999,
            askingPrice: -1m,
            originalPrice: 0m,
            ageInMonths: -1);

        (errors.Count).Should().Be(6);
    }
}
