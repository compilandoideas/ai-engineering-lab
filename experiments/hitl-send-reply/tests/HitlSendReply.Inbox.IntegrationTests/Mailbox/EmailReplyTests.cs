using HitlSendReply.Contracts.Mailbox;
using HitlSendReply.Inbox.Mailbox;
using Xunit;

namespace HitlSendReply.Inbox.IntegrationTests.Mailbox;

/// <summary>
/// The reply entity on its own. Kept apart from <see cref="MailboxServiceTests"/>: that class builds a
/// Postgres container when it is created, which throws without Docker.
/// </summary>
public sealed class EmailReplyTests
{
    [Fact]
    public void The_first_decision_on_a_reply_is_the_one_kept()
    {
        var reply = new EmailReply { RunId = "run-1", CallId = "call-1", Recipient = "a@example.com", Text = "Hi" };

        Assert.True(reply.Decide(true, null, "ana", DateTimeOffset.UtcNow));
        Assert.False(reply.Decide(false, "late", "luis", DateTimeOffset.UtcNow));
        Assert.Equal((ReplyStatus.Approved, "ana"), (reply.Status, reply.Reviewer));
    }
}
