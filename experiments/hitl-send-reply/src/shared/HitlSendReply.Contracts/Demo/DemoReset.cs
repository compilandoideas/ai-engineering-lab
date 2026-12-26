namespace HitlSendReply.Contracts.Demo;

/// <summary>
/// Back to the sample data, for a demo: everything created while trying it is removed. The routes
/// exist only in Development and ask for this header, so a page on another site cannot call them.
/// </summary>
public static class DemoReset
{
    public const string ApiRoute = "api/demo/reset";

    public const string MailboxRoute = "mailbox/demo/reset";

    public const string Header = "X-Demo-Reset";

    public const string HeaderValue = "yes";
}
