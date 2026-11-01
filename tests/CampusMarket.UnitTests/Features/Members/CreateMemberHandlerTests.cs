using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Members.CreateMember;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Members;

public sealed class CreateMemberHandlerTests
{
    private readonly InMemoryMemberRepository _members = new();
    private readonly CreateMemberHandler _handler;

    public CreateMemberHandlerTests()
    {
        _handler = new CreateMemberHandler(_members, new InMemoryUnitOfWork());
    }

    [Fact]
    public async Task Given_ValidMemberData_When_CreatingMember_Then_CreatesAndPersistsMember()
    {
        // Arrange
        var command = new CreateMemberCommand("Ana Gomez", "ana@campus.edu");

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Ana Gomez");
        result.Value.Email.Should().Be("ana@campus.edu");

        var stored = await _members.GetByIdAsync(result.Value.Id);
        stored.IsSuccess.Should().BeTrue();
        stored.Value.Id.Should().Be(result.Value.Id);
    }

    [Theory]
    [InlineData("", "valid@campus.edu")]
    [InlineData("Ana", "not-an-email")]
    public async Task Given_InvalidInput_When_CreatingMember_Then_ReturnsValidationError(string name, string email)
    {
        // Arrange
        var command = new CreateMemberCommand(name, email);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Validation.Invalid");
    }

    [Fact]
    public async Task Given_ExistingEmail_When_CreatingMember_Then_ReturnsConflict()
    {
        // Arrange
        await _members.AddAsync(TestData.NewMember("Ana", "ana@campus.edu"));
        var command = new CreateMemberCommand("Ana Clone", "ANA@CAMPUS.EDU");

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Member.EmailExists");
    }

    [Fact]
    public async Task Given_FailingRepository_When_CreatingMember_Then_ReturnsRepositoryError()
    {
        // Arrange
        var failing = new FailingMemberRepository(_members)
        {
            AddError = Error.Conflict("Member.DuplicateId", "duplicate")
        };
        var handler = new CreateMemberHandler(failing, new InMemoryUnitOfWork());
        var command = new CreateMemberCommand("Ana", "ana@campus.edu");

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Member.DuplicateId");
    }

    [Fact]
    public async Task Given_FailingUnitOfWork_When_CreatingMember_Then_ReturnsSaveError()
    {
        // Arrange
        var handler = new CreateMemberHandler(
            _members,
            new FailingUnitOfWork(Error.Conflict("Persistence.Conflict", "commit failed")));
        var command = new CreateMemberCommand("Ana", "ana@campus.edu");

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Persistence.Conflict");
    }
}
