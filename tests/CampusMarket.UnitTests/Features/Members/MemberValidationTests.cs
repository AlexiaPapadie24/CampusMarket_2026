using CampusMarket.Api.Features.Members;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Members;

public sealed class MemberValidationTests
{
    [Fact]
    public void Given_ValidNameAndEmail_When_Validating_Then_ReturnsNoErrors()
    {
        // Act
        var errors = MemberValidation.Validate("Ana Gomez", "ana@campus.edu");

        // Assert
        errors.Should().BeEmpty();
    }

    [Fact]
    public void Given_MaximumLengths_When_Validating_Then_ReturnsNoErrors()
    {
        // Act
        var errors = MemberValidation.Validate(
            new string('a', MemberValidation.MaxNameLength),
            new string('a', MemberValidation.MaxEmailLength - 5) + "@b.co");

        // Assert
        errors.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_EmptyOrWhitespaceName_When_Validating_Then_ReturnsNameRequiredError(string? name)
    {
        // Act
        var errors = MemberValidation.Validate(name, "ana@campus.edu");

        // Assert
        errors.Should().Contain("Name is required.");
    }

    [Fact]
    public void Given_NameExceedingMaxLength_When_Validating_Then_ReturnsNameTooLongError()
    {
        // Act
        var errors = MemberValidation.Validate(
            new string('a', MemberValidation.MaxNameLength + 1),
            "ana@campus.edu");

        // Assert
        errors.Should().Contain($"Name must be at most {MemberValidation.MaxNameLength} characters.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_EmptyOrWhitespaceEmail_When_Validating_Then_ReturnsEmailRequiredError(string? email)
    {
        // Act
        var errors = MemberValidation.Validate("Ana Gomez", email);

        // Assert
        errors.Should().Contain("Email is required.");
    }

    [Fact]
    public void Given_EmailExceedingMaxLength_When_Validating_Then_ReturnsEmailTooLongError()
    {
        // Act
        var errors = MemberValidation.Validate(
            "Ana Gomez",
            new string('a', MemberValidation.MaxEmailLength - 4) + "@b.co");

        // Assert
        errors.Should().Contain($"Email must be at most {MemberValidation.MaxEmailLength} characters.");
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("ana@campus")]
    [InlineData("ana campus@edu")]
    public void Given_MalformedEmail_When_Validating_Then_ReturnsMalformedEmailError(string email)
    {
        // Act
        var errors = MemberValidation.Validate("Ana Gomez", email);

        // Assert
        errors.Should().Contain("Email is not a valid email address.");
    }

    [Fact]
    public void Given_MultipleInvalidFields_When_Validating_Then_ReportsAllErrors()
    {
        // Act
        var errors = MemberValidation.Validate("", "not-an-email");

        // Assert
        errors.Should().HaveCount(2);
    }
}
