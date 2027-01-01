using HitlSendReply.Modules.Replies.Domain.Tickets;
using Xunit;

namespace HitlSendReply.Modules.Replies.UnitTests.Tickets;

public class TicketIdTests
{
    [Theory]
    [InlineData("T-1001")]
    [InlineData("t-1001")]
    [InlineData(" T-1001 ")]
    public void An_id_typed_by_a_model_or_a_person_matches_its_ticket(string typed) =>
        Assert.True(new TicketId("T-1001").Matches(new TicketId(typed)));

    [Fact]
    public void Another_ticket_does_not_match() =>
        Assert.False(new TicketId("T-1001").Matches(new TicketId("T-1002")));

    [Fact]
    public void Equality_is_exact_so_a_stored_id_is_never_confused_with_how_it_was_typed()
    {
        Assert.Equal(new TicketId("T-1001"), new TicketId("T-1001"));
        Assert.NotEqual(new TicketId("T-1001"), new TicketId("t-1001"));
    }

    [Fact]
    public void An_id_reads_as_the_text_it_wraps() =>
        Assert.Equal("Ticket T-1001", $"Ticket {new TicketId("T-1001")}");
}
