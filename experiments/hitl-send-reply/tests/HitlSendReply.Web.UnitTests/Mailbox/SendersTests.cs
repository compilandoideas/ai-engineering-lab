using HitlSendReply.Web.Client.Mailbox;
using Xunit;

namespace HitlSendReply.Web.UnitTests.Mailbox;

/// <summary>How the inbox screen shows a sender in the list.</summary>
public sealed class SendersTests
{
    [Theory]
    [InlineData("ana.perez@example.com", "Ana Perez")]
    [InlineData("li.wang@example.com", "Li Wang")]
    [InlineData("billing@northwind.example", "Northwind Billing")]
    [InlineData("chat-session-88", "chat-session-88")]
    [InlineData(".@example.com", ".@example.com")]
    public void A_sender_is_shown_by_a_name_from_the_address(string address, string name)
    {
        Assert.Equal(name, Senders.DisplayName(address));
    }

    [Fact]
    public void A_sender_keeps_the_same_color()
    {
        Assert.Equal(Senders.Tint("Ana.Perez@example.com"), Senders.Tint("ana.perez@example.com"));
        Assert.StartsWith("tint-", Senders.Tint("li.wang@example.com"));
    }
}
