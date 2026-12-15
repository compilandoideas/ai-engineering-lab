using MailKit.Security;

namespace HitlSendReply.Modules.Notifications.Infrastructure.Gateway;

/// <summary>
/// Where replies are delivered and from which address. The sender's name is in each language's
/// template (Templates/reply.&lt;language&gt;.sbn). The "mailpit" connection string from the AppHost
/// (Endpoint=smtp://host:port) sets the host and port; the "Smtp" section can set the rest.
/// </summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = "";

    public int Port { get; set; } = 25;

    public string FromAddress { get; set; } = "support@example.com";

    /// <summary>
    /// TLS by default: the connection must be upgraded with STARTTLS. Only the Aspire mail server
    /// (Mailpit, a local container that delivers nothing) is reached in plain text.
    /// </summary>
    public SecureSocketOptions Security { get; set; } = SecureSocketOptions.StartTls;

    /// <summary>
    /// Host and port from the Aspire connection string of Mailpit, such as "Endpoint=smtp://localhost:1025".
    /// Mailpit speaks no TLS, so this connection is plain text.
    /// </summary>
    internal void UseConnectionString(string connectionString)
    {
        const string prefix = "Endpoint=";
        var endpoint = connectionString.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? connectionString[prefix.Length..]
            : connectionString;
        var uri = new Uri(endpoint);
        Host = uri.Host;
        Port = uri.Port;
        Security = SecureSocketOptions.None;
    }
}
