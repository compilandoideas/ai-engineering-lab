namespace HitlSendReply.Modules.Notifications.Infrastructure.Gateway;

/// <summary>
/// Where replies are delivered and who signs them. The "mailpit" connection string from the AppHost
/// (Endpoint=smtp://host:port) sets the host and port; the "Smtp" section can set the rest.
/// </summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = "";

    public int Port { get; set; } = 25;

    public string FromAddress { get; set; } = "support@example.com";

    public string FromName { get; set; } = "Support";

    /// <summary>Host and port from an Aspire connection string such as "Endpoint=smtp://localhost:1025".</summary>
    internal void UseConnectionString(string connectionString)
    {
        const string prefix = "Endpoint=";
        var endpoint = connectionString.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? connectionString[prefix.Length..]
            : connectionString;
        var uri = new Uri(endpoint);
        Host = uri.Host;
        Port = uri.Port;
    }
}
