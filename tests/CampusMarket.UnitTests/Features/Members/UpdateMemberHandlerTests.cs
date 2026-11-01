using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Members.UpdateMember;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Members;

public sealed class UpdateMemberHandlerTests
{
    private readonly InMemoryMemberRepository _members = new();
    private readonly UpdateMemberHandler _handler;

    public UpdateMemberHandlerTests()
    {
        _handler = new UpdateMemberHandler(_members, new InMemoryUnitOfWork());
    }

    [Fact]
    public async Task Given_ValidUpdates_When_UpdatingMember_Then_UpdatesNameAndEmail()
    {
        // Arrange
        var member = TestData.NewMember();
        await _members.AddAsync(member);

        // Act
        var result = await _handler.HandleAsync(
            new UpdateMemberCommand(member.Id, "Ana Updated", "ana.updated@campus.edu"));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Ana Updated");
        result.Value.Email.Should().Be("ana.updated@campus.edu");

        var stored = await _members.GetByIdAsync(member.Id);
        stored.IsSuccess.Should().BeTrue();
        stored.Value.Email.Value.Should().Be("ana.updated@campus.edu");
    }

    [Fact]
    public async Task Given_SameEmail_When_UpdatingMember_Then_AllowsKeepingOwnEmail()
    {
        // Arrange
        var member = TestData.NewMember();
        await _members.AddAsync(member);

        // Act
        var result = await _handler.HandleAsync(
            new UpdateMemberCommand(member.Id, "Ana Gomez", "ANA@campus.edu"));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Email.Should().Be("ana@campus.edu"); // emails are normalized to lowercase
    }

    [Fact]
    public async Task Given_NonExistentMember_When_UpdatingMember_Then_ReturnsNotFoundError()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var result = await _handler.HandleAsync(
            new UpdateMemberCommand(nonExistentId, "Someone", "someone@campus.edu"));

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Member.NotFound");
    }

    [Theory]
    [InlineData("", "valid@campus.edu")]
    [InlineData("Name", "not-an-email")]
    public async Task Given_InvalidBody_When_UpdatingMember_Then_ReturnsValidationError(string name, string email)
    {
        // Arrange
        var member = TestData.NewMember();
        await _members.AddAsync(member);

        // Act
        var result = await _handler.HandleAsync(new UpdateMemberCommand(member.Id, name, email));

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Validation.Invalid");
    }

    [Fact]
    public async Task Given_EmailBelongingToAnotherMember_When_UpdatingMember_Then_ReturnsConflictError()
    {
        // Arrange
        var ana = TestData.NewMember("Ana", "ana@campus.edu");
        var bob = TestData.NewMember("Bob", "bob@campus.edu");
        await _members.AddAsync(ana);
        await _members.AddAsync(bob);

        // Act
        var result = await _handler.HandleAsync(
            new UpdateMemberCommand(ana.Id, "Ana", "bob@campus.edu"));

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Member.EmailExists");
    }

    [Fact]
    public async Task Given_EmailDiffersOnlyByCase_When_UpdatingMember_Then_ReturnsConflictError()
    {
        // Arrange
        var ana = TestData.NewMember("Ana", "ana@campus.edu");
        var bob = TestData.NewMember("Bob", "bob@campus.edu");
        await _members.AddAsync(ana);
        await _members.AddAsync(bob);

        // Act
        var result = await _handler.HandleAsync(
            new UpdateMemberCommand(ana.Id, "Ana", "BOB@CAMPUS.EDU"));

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Member.EmailExists");
    }

    [Fact]
    public async Task Given_FailingRepository_When_UpdatingMember_Then_ReturnsRepositoryError()
    {
        // Arrange
        var member = TestData.NewMember();
        await _members.AddAsync(member);
        var failing = new FailingMemberRepository(_members)
        {
            UpdateError = Error.Conflict("Member.EmailExists", "duplicate")
        };
        var handler = new UpdateMemberHandler(failing, new InMemoryUnitOfWork());

        // Act
        var result = await handler.HandleAsync(
            new UpdateMemberCommand(member.Id, "Ana", "ana@campus.edu"));

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Member.EmailExists");
    }

    [Fact]
    public async Task Given_FailingUnitOfWork_When_UpdatingMember_Then_ReturnsSaveError()
    {
        // Arrange
        var member = TestData.NewMember();
        await _members.AddAsync(member);
        var handler = new UpdateMemberHandler(
            _members,
            new FailingUnitOfWork(Error.Conflict("Persistence.Conflict", "commit failed")));

        // Act
        var result = await handler.HandleAsync(
            new UpdateMemberCommand(member.Id, "Ana", "ana@campus.edu"));

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Persistence.Conflict");
    }
}
