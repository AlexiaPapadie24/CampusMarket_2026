using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Members.UpdateMember;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using Xunit;

namespace CampusMarket.UnitTests.Features.Members;

public class UpdateMemberHandlerTests
{
    private readonly InMemoryMemberRepository _members = new();
    private readonly UpdateMemberHandler _handler;

    public UpdateMemberHandlerTests()
    {
        _handler = new UpdateMemberHandler(_members, new InMemoryUnitOfWork());
    }

    [Fact]
    public async Task HandleAsync_UpdatesNameAndEmail()
    {
        var member = TestData.NewMember();
        await _members.AddAsync(member);

        var result = await _handler.HandleAsync(
            new UpdateMemberCommand(member.Id, "Ana Updated", "ana.updated@campus.edu"));

        Assert.True(result.IsSuccess);
        Assert.Equal("Ana Updated", result.Value.Name);
        Assert.Equal("ana.updated@campus.edu", result.Value.Email.Value);

        var stored = await _members.GetByIdAsync(member.Id);
        Assert.Equal("ana.updated@campus.edu", stored.Value.Email.Value);
    }

    [Fact]
    public async Task HandleAsync_AllowsKeepingOwnEmail()
    {
        var member = TestData.NewMember();
        await _members.AddAsync(member);

        var result = await _handler.HandleAsync(
            new UpdateMemberCommand(member.Id, "Ana Gomez", "ANA@campus.edu"));

        Assert.True(result.IsSuccess);
        Assert.Equal("ana@campus.edu", result.Value.Email.Value); // emails are normalized to lowercase
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenMemberDoesNotExist()
    {
        var result = await _handler.HandleAsync(
            new UpdateMemberCommand(Guid.NewGuid(), "Someone", "someone@campus.edu"));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Equal("Member.NotFound", result.Error.Code);
    }

    [Theory]
    [InlineData("", "valid@campus.edu")]
    [InlineData("Name", "not-an-email")]
    public async Task HandleAsync_ReturnsValidationError_WhenBodyIsInvalid(string name, string email)
    {
        var member = TestData.NewMember();
        await _members.AddAsync(member);

        var result = await _handler.HandleAsync(new UpdateMemberCommand(member.Id, name, email));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal("Validation.Invalid", result.Error.Code);
    }

    [Fact]
    public async Task HandleAsync_ReturnsConflict_WhenEmailBelongsToAnotherMember()
    {
        var ana = TestData.NewMember("Ana", "ana@campus.edu");
        var bob = TestData.NewMember("Bob", "bob@campus.edu");
        await _members.AddAsync(ana);
        await _members.AddAsync(bob);

        var result = await _handler.HandleAsync(
            new UpdateMemberCommand(ana.Id, "Ana", "bob@campus.edu"));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("Member.EmailExists", result.Error.Code);
    }

    [Fact]
    public async Task HandleAsync_ReturnsConflict_WhenEmailDiffersOnlyByCase()
    {
        var ana = TestData.NewMember("Ana", "ana@campus.edu");
        var bob = TestData.NewMember("Bob", "bob@campus.edu");
        await _members.AddAsync(ana);
        await _members.AddAsync(bob);

        var result = await _handler.HandleAsync(
            new UpdateMemberCommand(ana.Id, "Ana", "BOB@CAMPUS.EDU"));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("Member.EmailExists", result.Error.Code);
    }

    [Fact]
    public async Task HandleAsync_ReturnsRepositoryError_WhenUpdateFails()
    {
        var member = TestData.NewMember();
        await _members.AddAsync(member);
        var failing = new FailingMemberRepository(_members)
        {
            UpdateError = Error.Conflict("Member.EmailExists", "duplicate")
        };
        var handler = new UpdateMemberHandler(failing, new InMemoryUnitOfWork());

        var result = await handler.HandleAsync(
            new UpdateMemberCommand(member.Id, "Ana", "ana@campus.edu"));

        ResultAssert.Failed(result, ErrorType.Conflict, "Member.EmailExists");
    }

    [Fact]
    public async Task HandleAsync_ReturnsSaveError_WhenUnitOfWorkFails()
    {
        var member = TestData.NewMember();
        await _members.AddAsync(member);
        var handler = new UpdateMemberHandler(
            _members,
            new FailingUnitOfWork(Error.Conflict("Persistence.Conflict", "commit failed")));

        var result = await handler.HandleAsync(
            new UpdateMemberCommand(member.Id, "Ana", "ana@campus.edu"));

        ResultAssert.Failed(result, ErrorType.Conflict, "Persistence.Conflict");
    }
}
