using CampusMarket.Api.Domain.ValueObjects;
using Xunit;

namespace CampusMarket.UnitTests.Domain;

public class EmailTests
{
    [Theory]
    [InlineData("user@example.com")]
    [InlineData("test.user@domain.co.uk")]
    public void Given_ValidEmail_When_Create_Then_Succeeds(string address)
    {
        var result = Email.Create(address);
        Assert.True(result.IsSuccess);
        Assert.Equal(address.ToLowerInvariant(), result.Value.Value);
        Assert.Equal(address.ToLowerInvariant(), result.Value.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Given_EmptyEmail_When_Create_Then_ReturnsEmptyError(string? address)
    {
        var result = Email.Create(address);
        Assert.False(result.IsSuccess);
        Assert.Equal("Email.Empty", result.Error!.Code);
    }

    [Fact]
    public void Given_TooLongEmail_When_Create_Then_ReturnsTooLongError()
    {
        var longEmail = new string('a', 246) + "@example.com";
        var result = Email.Create(longEmail);
        Assert.False(result.IsSuccess);
        Assert.Equal("Email.TooLong", result.Error!.Code);
    }

    [Theory]
    [InlineData("invalid-email")]
    [InlineData("user@.com")]
    [InlineData("@domain.com")]
    public void Given_InvalidFormatEmail_When_Create_Then_ReturnsInvalidError(string address)
    {
        var result = Email.Create(address);
        Assert.False(result.IsSuccess);
        Assert.Equal("Email.Invalid", result.Error!.Code);
    }
}
