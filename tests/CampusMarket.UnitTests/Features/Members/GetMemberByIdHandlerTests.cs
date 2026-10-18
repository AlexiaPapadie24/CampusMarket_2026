using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Members.GetMemberById;
using CampusMarket.Api.Infrastructure;
using Xunit;

namespace CampusMarket.UnitTests.Features.Members;

public class GetMemberByIdHandlerTests
{
    private readonly InMemoryMemberRepository _members = new();
    private readonly GetMemberByIdHandler _handler;

    public GetMemberByIdHandlerTests()
    {
        _handler = new GetMemberByIdHandler(_members);
    }

    [Fact]
    public async Task HandleAsync_ReturnsMember_WhenMemberExists()
    {
        var member = TestData.NewMember();
        await _members.AddAsync(member);

        var result = await _handler.HandleAsync(new GetMemberByIdQuery(member.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal(member.Id, result.Value.Id);
        Assert.Equal(member.Name, result.Value.Name);
        Assert.Equal(member.Email.Value, result.Value.Email.Value);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenMemberDoesNotExist()
    {
        var result = await _handler.HandleAsync(new GetMemberByIdQuery(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Equal("Member.NotFound", result.Error.Code);
    }
}
