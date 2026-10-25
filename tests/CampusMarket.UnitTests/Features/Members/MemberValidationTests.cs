using CampusMarket.Api.Features.Members;
using Xunit;

namespace CampusMarket.UnitTests.Features.Members;

public class MemberValidationTests
{
    [Fact]
    public void Validate_ReturnsNoErrors_WhenNameAndEmailAreValid()
    {
        var errors = MemberValidation.Validate("Ana Gomez", "ana@campus.edu");

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_ReturnsNoErrors_AtTheMaximumLengths()
    {
        var errors = MemberValidation.Validate(
            new string('a', MemberValidation.MaxNameLength),
            new string('a', MemberValidation.MaxEmailLength - 5) + "@b.co");

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_RequiresName(string? name)
    {
        var errors = MemberValidation.Validate(name, "ana@campus.edu");

        Assert.Contains("Name is required.", errors);
    }

    [Fact]
    public void Validate_RejectsNameLongerThanTheLimit()
    {
        var errors = MemberValidation.Validate(
            new string('a', MemberValidation.MaxNameLength + 1),
            "ana@campus.edu");

        Assert.Contains($"Name must be at most {MemberValidation.MaxNameLength} characters.", errors);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_RequiresEmail(string? email)
    {
        var errors = MemberValidation.Validate("Ana Gomez", email);

        Assert.Contains("Email is required.", errors);
    }

    [Fact]
    public void Validate_RejectsEmailLongerThanTheLimit()
    {
        var errors = MemberValidation.Validate(
            "Ana Gomez",
            new string('a', MemberValidation.MaxEmailLength - 4) + "@b.co");

        Assert.Contains($"Email must be at most {MemberValidation.MaxEmailLength} characters.", errors);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("ana@campus")]
    [InlineData("ana campus@edu")]
    public void Validate_RejectsMalformedEmail(string email)
    {
        var errors = MemberValidation.Validate("Ana Gomez", email);

        Assert.Contains("Email is not a valid email address.", errors);
    }

    [Fact]
    public void Validate_ReportsEveryProblem()
    {
        var errors = MemberValidation.Validate("", "not-an-email");

        Assert.Equal(2, errors.Count);
    }
}
