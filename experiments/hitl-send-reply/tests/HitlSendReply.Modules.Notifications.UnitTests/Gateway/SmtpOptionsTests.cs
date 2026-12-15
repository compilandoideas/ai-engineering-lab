using HitlSendReply.Modules.Notifications.Infrastructure.Gateway;
using MailKit.Security;
using Xunit;

namespace HitlSendReply.Modules.Notifications.UnitTests.Gateway;

public class SmtpOptionsTests
{
    [Fact]
    public void A_configured_mail_server_requires_tls() =>
        Assert.Equal(SecureSocketOptions.StartTls, new SmtpOptions().Security);

    [Fact]
    public void Only_the_aspire_mail_server_is_reached_in_plain_text()
    {
        var options = new SmtpOptions();

        options.UseConnectionString("Endpoint=smtp://localhost:1025");

        Assert.Equal(("localhost", 1025, SecureSocketOptions.None), (options.Host, options.Port, options.Security));
    }
}
