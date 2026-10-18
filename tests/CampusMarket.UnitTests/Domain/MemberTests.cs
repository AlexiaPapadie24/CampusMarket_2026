using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using Xunit;

namespace CampusMarket.UnitTests.Domain;

public class MemberTests
{
    [Fact]
    public void Create_Valid_TrimsNameAndNormalizesEmail()
    {
        var result = Member.Create("  Ana Gomez ", "  ANA@Campus.edu ");

        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
        Assert.Equal("Ana Gomez", result.Value.Name);
        Assert.Equal("ana@campus.edu", result.Value.Email.Value);
    }

    [Fact]
    public void Create_GeneratesDistinctIds()
    {
        var first = Member.Create("Ana", "ana@campus.edu").Value;
        var second = Member.Create("Bob", "bob@campus.edu").Value;

        Assert.NotEqual(first.Id, second.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_RejectsEmptyName(string? name)
        => ResultAssert.Failed(Member.Create(name, "ana@campus.edu"), ErrorType.Validation, "Member.NameEmpty");

    [Fact]
    public void Create_RejectsTooLongName()
        => ResultAssert.Failed(
            Member.Create(new string('a', Member.MaxNameLength + 1), "ana@campus.edu"),
            ErrorType.Validation, "Member.NameTooLong");

    [Fact]
    public void Create_AcceptsNameOfMaximumLength()
        => Assert.True(Member.Create(new string('a', Member.MaxNameLength), "ana@campus.edu").IsSuccess);

    [Theory]
    [InlineData("not-an-email", "Email.Invalid")]
    [InlineData("", "Email.Empty")]
    [InlineData(null, "Email.Empty")]
    public void Create_RejectsInvalidEmail(string? email, string code)
        => ResultAssert.Failed(Member.Create("Ana", email), ErrorType.Validation, code);

    [Fact]
    public void Update_Valid_ChangesNameAndEmail()
    {
        var member = TestData.NewMember("Ana", "ana@campus.edu");

        var result = member.Update("Ana Updated", "Ana.Updated@campus.edu");

        Assert.True(result.IsSuccess);
        Assert.Equal("Ana Updated", member.Name);
        Assert.Equal("ana.updated@campus.edu", member.Email.Value);
    }

    [Theory]
    [InlineData("", "valid@campus.edu")]
    [InlineData("Name", "not-an-email")]
    public void Update_Invalid_LeavesStateUnchanged(string name, string email)
    {
        var member = TestData.NewMember("Ana", "ana@campus.edu");

        var result = member.Update(name, email);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal("Ana", member.Name);
        Assert.Equal("ana@campus.edu", member.Email.Value);
    }
}
