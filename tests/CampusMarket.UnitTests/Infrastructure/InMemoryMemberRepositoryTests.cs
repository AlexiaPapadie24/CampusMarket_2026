using CampusMarket.Api.Common;
using CampusMarket.Api.Infrastructure;
using Xunit;

namespace CampusMarket.UnitTests.Infrastructure;

public class InMemoryMemberRepositoryTests
{
    [Fact]
    public async Task AddAsync_RejectsDuplicateId()
    {
        var repository = new InMemoryMemberRepository();
        var member = TestData.NewMember("Ana", "ana@campus.edu");
        await repository.AddAsync(member);

        var duplicate = TestData.NewMember("Ana clone", "ana.clone@campus.edu");
        TestData.WithId(duplicate, member.Id);

        var result = await repository.AddAsync(duplicate);

        Assert.False(result.IsSuccess);
        Assert.Equal("Member.DuplicateId", result.Error!.Code);
    }

    [Fact]
    public async Task AddAsync_RejectsDuplicateEmail_CaseInsensitive()
    {
        var repository = new InMemoryMemberRepository();
        await repository.AddAsync(TestData.NewMember("Ana", "ana@campus.edu"));

        var result = await repository.AddAsync(TestData.NewMember("Ana clone", "ANA@CAMPUS.EDU"));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("Member.EmailExists", result.Error.Code);
    }

    [Fact]
    public async Task GetByEmailAsync_IsCaseInsensitive()
    {
        var repository = new InMemoryMemberRepository();
        var member = TestData.NewMember("Ana", "ana@campus.edu");
        await repository.AddAsync(member);

        var result = await repository.GetByEmailAsync("ANA@CAMPUS.EDU");

        Assert.True(result.IsSuccess);
        Assert.Equal(member.Id, result.Value.Id);
    }

    [Fact]
    public async Task UpdateAsync_RejectsEmailOwnedByAnotherMember()
    {
        var repository = new InMemoryMemberRepository();
        var ana = TestData.NewMember("Ana", "ana@campus.edu");
        var bob = TestData.NewMember("Bob", "bob@campus.edu");
        await repository.AddAsync(ana);
        await repository.AddAsync(bob);

        ana.Update(ana.Name, "bob@campus.edu");
        var result = await repository.UpdateAsync(ana);

        Assert.False(result.IsSuccess);
        Assert.Equal("Member.EmailExists", result.Error!.Code);
    }

    [Fact]
    public async Task UpdateAsync_AllowsKeepingOwnEmail()
    {
        var repository = new InMemoryMemberRepository();
        var ana = TestData.NewMember("Ana", "ana@campus.edu");
        await repository.AddAsync(ana);

        ana.Update(ana.Name, "ANA@campus.edu");
        var result = await repository.UpdateAsync(ana);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task UpdateAsync_FailsCleanly_WhenIdDoesNotExist()
    {
        var repository = new InMemoryMemberRepository();
        var member = TestData.NewMember();

        var result = await repository.UpdateAsync(member);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Equal("Member.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsSnapshot_NotLiveCollection()
    {
        var repository = new InMemoryMemberRepository();
        await repository.AddAsync(TestData.NewMember("Ana", "ana@campus.edu"));
        await repository.AddAsync(TestData.NewMember("Bob", "bob@campus.edu"));

        var snapshot = await repository.GetAllAsync();
        await repository.AddAsync(TestData.NewMember("Eve", "eve@campus.edu"));

        Assert.Equal(2, snapshot.Count);
    }

    [Fact]
    public async Task ConcurrentAddAndDelete_DoesNotThrow()
    {
        var repository = new InMemoryMemberRepository();
        var members = Enumerable.Range(0, 500)
            .Select(i => TestData.NewMember($"Member {i}", $"member{i}@campus.edu"))
            .ToList();

        var mixed = new List<Task>();
        mixed.AddRange(members.Select(m => Task.Run(() => repository.AddAsync(m))));
        mixed.AddRange(members.Select(m => Task.Run(() => repository.DeleteAsync(m.Id))));

        var exception = await Record.ExceptionAsync(() => Task.WhenAll(mixed));

        Assert.Null(exception);
    }
}
