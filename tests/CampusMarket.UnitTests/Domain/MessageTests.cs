using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Domain;

public sealed class MessageTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidData_ReturnsTrimmedMessage()
    {
        var listingId = Guid.NewGuid();
        var senderId = Guid.NewGuid();
        var recipientId = Guid.NewGuid();

        var result = Message.Create(listingId, senderId, recipientId, "  Salut, mai este valabil?  ", Now);

        result.IsSuccess.Should().BeTrue();
        result.Value.ListingId.Should().Be(listingId);
        result.Value.SenderId.Should().Be(senderId);
        result.Value.RecipientId.Should().Be(recipientId);
        result.Value.Body.Should().Be("Salut, mai este valabil?");
        result.Value.SentAt.Should().Be(Now);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyBody_FailsValidation(string? body)
        => ResultAssert.Failed(
            Message.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), body, Now),
            ErrorType.Validation,
            "Message.Empty");

    [Fact]
    public void Create_WithBodyOverMaxLength_FailsValidation()
    {
        var tooLong = new string('a', Message.MaxLength + 1);

        ResultAssert.Failed(
            Message.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), tooLong, Now),
            ErrorType.Validation,
            "Message.TooLong");
    }

    [Fact]
    public void Create_WhenSenderEqualsRecipient_FailsValidation()
    {
        var sameUser = Guid.NewGuid();

        ResultAssert.Failed(
            Message.Create(Guid.NewGuid(), sameUser, sameUser, "Test", Now),
            ErrorType.Validation,
            "Message.SelfChat");
    }

    [Fact]
    public void Create_WithEmptyListingId_FailsValidation()
        => ResultAssert.Failed(
            Message.Create(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), "Test", Now),
            ErrorType.Validation,
            "Message.ListingRequired");

    [Fact]
    public void Create_WithEmptySenderId_FailsValidation()
        => ResultAssert.Failed(
            Message.Create(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), "Test", Now),
            ErrorType.Validation,
            "Message.SenderRequired");

    [Fact]
    public void Create_WithEmptyRecipientId_FailsValidation()
        => ResultAssert.Failed(
            Message.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, "Test", Now),
            ErrorType.Validation,
            "Message.RecipientRequired");

    [Fact]
    public void MarkAsRead_WhenCalledMoreThanOnce_PreservesFirstReadTime()
    {
        var message = Message.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Test", Now).Value;
        var firstReadAt = Now.AddMinutes(1);

        message.MarkAsRead(firstReadAt);
        message.MarkAsRead(Now.AddMinutes(2));

        Assert.Equal(firstReadAt, message.ReadAt);
    }
}
