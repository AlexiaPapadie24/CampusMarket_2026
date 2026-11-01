using CampusMarket.Api.Common;
using CampusMarket.Api.Infrastructure;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Infrastructure;

public class InMemoryMemberRepositoryTests
{
    [Fact]
    public async Task Given_InMemoryMember_When_Adding_Then_RejectsDuplicateId()
    {
        var repository = new InMemoryMemberRepository();
        var member = TestData.NewMember("Ana", "ana@campus.edu");
        await repository.AddAsync(member);

        var duplicate = TestData.NewMember("Ana clone", "ana.clone@campus.edu");
        TestData.WithId(duplicate, member.Id);

        var result = await repository.AddAsync(duplicate);

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Code).Should().Be("Member.DuplicateId");
    }

    [Fact]
    public async Task Given_InMemoryMember_When_Adding_Then_RejectsDuplicateEmailCaseInsensitive()
    {
        var repository = new InMemoryMemberRepository();
        await repository.AddAsync(TestData.NewMember("Ana", "ana@campus.edu"));

        var result = await repository.AddAsync(TestData.NewMember("Ana clone", "ANA@CAMPUS.EDU"));

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.Conflict);
        (result.Error.Code).Should().Be("Member.EmailExists");
    }

    [Fact]
    public async Task Given_InMemoryMember_When_Executing_Then_IsCaseInsensitive()
    {
        var repository = new InMemoryMemberRepository();
        var member = TestData.NewMember("Ana", "ana@campus.edu");
        await repository.AddAsync(member);

        var result = await repository.GetByEmailAsync("ANA@CAMPUS.EDU");

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Id).Should().Be(member.Id);
    }

    [Fact]
    public async Task Given_InMemoryMember_When_Updating_Then_RejectsEmailOwnedByAnotherMember()
    {
        var repository = new InMemoryMemberRepository();
        var ana = TestData.NewMember("Ana", "ana@campus.edu");
        var bob = TestData.NewMember("Bob", "bob@campus.edu");
        await repository.AddAsync(ana);
        await repository.AddAsync(bob);

        ana.Update(ana.Name, "bob@campus.edu");
        var result = await repository.UpdateAsync(ana);

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Code).Should().Be("Member.EmailExists");
    }

    [Fact]
    public async Task Given_InMemoryMember_When_Updating_Then_AllowsKeepingOwnEmail()
    {
        var repository = new InMemoryMemberRepository();
        var ana = TestData.NewMember("Ana", "ana@campus.edu");
        await repository.AddAsync(ana);

        ana.Update(ana.Name, "ANA@campus.edu");
        var result = await repository.UpdateAsync(ana);

        (result.IsSuccess).Should().BeTrue();
    }

    [Fact]
    public async Task Given_InMemoryMember_When_Updating_Then_FailsCleanlyWhenIdDoesNotExist()
    {
        var repository = new InMemoryMemberRepository();
        var member = TestData.NewMember();

        var result = await repository.UpdateAsync(member);

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.NotFound);
        (result.Error.Code).Should().Be("Member.NotFound");
    }

    [Fact]
    public async Task Given_InMemoryMember_When_GettingAll_Then_ReturnsSnapshotNotLiveCollection()
    {
        var repository = new InMemoryMemberRepository();
        await repository.AddAsync(TestData.NewMember("Ana", "ana@campus.edu"));
        await repository.AddAsync(TestData.NewMember("Bob", "bob@campus.edu"));

        var snapshot = await repository.GetAllAsync();
        await repository.AddAsync(TestData.NewMember("Eve", "eve@campus.edu"));

        (snapshot.Count).Should().Be(2);
    }

    [Fact]
    public async Task Given_InMemoryMember_When_Executing_Then_DoesNotThrow()
    {
        var repository = new InMemoryMemberRepository();
        var members = Enumerable.Range(0, 500)
            .Select(i => TestData.NewMember($"Member {i}", $"member{i}@campus.edu"))
            .ToList();

        var mixed = new List<Task>();
        mixed.AddRange(members.Select(m => Task.Run(() => repository.AddAsync(m))));
        mixed.AddRange(members.Select(m => Task.Run(() => repository.DeleteAsync(m.Id))));

        var exception = await Record.ExceptionAsync(() => Task.WhenAll(mixed));

        (exception).Should().BeNull();
    }
}
