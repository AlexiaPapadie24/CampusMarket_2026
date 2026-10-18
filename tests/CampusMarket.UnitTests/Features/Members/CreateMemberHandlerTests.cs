using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Members.CreateMember;
using CampusMarket.Api.Infrastructure;
using Xunit;

namespace CampusMarket.UnitTests.Features.Members;

public class CreateMemberHandlerTests
{
    private readonly InMemoryMemberRepository _members = new();
    private readonly CreateMemberHandler _handler;

    public CreateMemberHandlerTests()
    {
        _handler = new CreateMemberHandler(_members, new InMemoryUnitOfWork());
    }

    [Fact]
    public async Task HandleAsync_CreatesMember()
    {
        var result = await _handler.HandleAsync(
            new CreateMemberCommand("Ana Gomez", "ana@campus.edu"));

        Assert.True(result.IsSuccess);
        Assert.Equal("Ana Gomez", result.Value.Name);
        Assert.Equal("ana@campus.edu", result.Value.Email.Value);

        var stored = await _members.GetByIdAsync(result.Value.Id);
        Assert.True(stored.IsSuccess);
        Assert.Equal(result.Value.Id, stored.Value.Id);
    }

    [Theory]
    [InlineData("", "valid@campus.edu")]
    [InlineData("Ana", "not-an-email")]
    public async Task HandleAsync_ReturnsValidationError_WhenInputIsInvalid(string name, string email)
    {
        var result = await _handler.HandleAsync(new CreateMemberCommand(name, email));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal("Validation.Invalid", result.Error.Code);
    }

    [Fact]
    public async Task HandleAsync_ReturnsConflict_WhenEmailAlreadyExists()
    {
        await _members.AddAsync(TestData.NewMember("Ana", "ana@campus.edu"));

        var result = await _handler.HandleAsync(
            new CreateMemberCommand("Ana Clone", "ANA@CAMPUS.EDU"));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("Member.EmailExists", result.Error.Code);
    }
}
