using HitlSendReply.Web.Client.Review;
using Xunit;

namespace HitlSendReply.Web.UnitTests.Review;

/// <summary>Who reviews is picked from the demo reviewers; the name goes with every decision.</summary>
public sealed class ReviewerSessionTests
{
    [Fact]
    public void Until_someone_is_picked_the_first_demo_reviewer_reviews()
    {
        Assert.Equal(ReviewerSession.Reviewers[0], new ReviewerSession().Current);
    }

    [Fact]
    public void A_demo_reviewer_can_be_picked()
    {
        var session = new ReviewerSession();

        session.Pick(ReviewerSession.Reviewers[1]);

        Assert.Equal(ReviewerSession.Reviewers[1], session.Current);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("someone.else@example.com")]
    public void A_name_that_is_not_a_demo_reviewer_is_not_taken(string? name)
    {
        var session = new ReviewerSession();
        session.Pick(ReviewerSession.Reviewers[2]);

        session.Pick(name);

        Assert.Equal(ReviewerSession.Reviewers[2], session.Current);
    }
}
