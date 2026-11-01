using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Domain;

public class MemberTests
{
    [Fact]
    public void Given_Member_When_Creating_Then_ValidTrimsNameAndNormalizesEmail()
    {
        var result = Member.Create("  Ana Gomez ", "  ANA@Campus.edu ");

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Id).Should().NotBe(Guid.Empty);
        (result.Value.Name).Should().Be("Ana Gomez");
        (result.Value.Email.Value).Should().Be("ana@campus.edu");
    }

    [Fact]
    public void Given_Member_When_Creating_Then_GeneratesDistinctIds()
    {
        var first = Member.Create("Ana", "ana@campus.edu").Value;
        var second = Member.Create("Bob", "bob@campus.edu").Value;

        (second.Id).Should().NotBe(first.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_Member_When_Creating_Then_RejectsEmptyName(string? name)
        => ResultAssert.Failed(Member.Create(name, "ana@campus.edu"), ErrorType.Validation, "Member.NameEmpty");

    [Fact]
    public void Given_Member_When_Creating_Then_RejectsTooLongName()
        => ResultAssert.Failed(
            Member.Create(new string('a', Member.MaxNameLength + 1), "ana@campus.edu"),
            ErrorType.Validation, "Member.NameTooLong");

    [Fact]
    public void Given_Member_When_Creating_Then_AcceptsNameOfMaximumLength()
        => (Member.Create(new string('a', Member.MaxNameLength), "ana@campus.edu").IsSuccess).Should().BeTrue();

    [Theory]
    [InlineData("not-an-email", "Email.Invalid")]
    [InlineData("", "Email.Empty")]
    [InlineData(null, "Email.Empty")]
    public void Given_Member_When_Creating_Then_RejectsInvalidEmail(string? email, string code)
        => ResultAssert.Failed(Member.Create("Ana", email), ErrorType.Validation, code);

    [Fact]
    public void Given_Member_When_Updating_Then_ValidChangesNameAndEmail()
    {
        var member = TestData.NewMember("Ana", "ana@campus.edu");

        var result = member.Update("Ana Updated", "Ana.Updated@campus.edu");

        (result.IsSuccess).Should().BeTrue();
        (member.Name).Should().Be("Ana Updated");
        (member.Email.Value).Should().Be("ana.updated@campus.edu");
    }

    [Theory]
    [InlineData("", "valid@campus.edu")]
    [InlineData("Name", "not-an-email")]
    public void Given_Member_When_Updating_Then_InvalidLeavesStateUnchanged(string name, string email)
    {
        var member = TestData.NewMember("Ana", "ana@campus.edu");

        var result = member.Update(name, email);

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.Validation);
        (member.Name).Should().Be("Ana");
        (member.Email.Value).Should().Be("ana@campus.edu");
    }
}
