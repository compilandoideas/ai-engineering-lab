var builder = DistributedApplication.CreateBuilder(args);

// Where Postgres comes from. Docker Hub by default; set Postgres:Registry (for example
// mirror.gcr.io) where Docker Hub rate-limits anonymous pulls.
var registry = builder.Configuration["Postgres:Registry"];

var postgres = builder.AddPostgres("postgres").WithDataVolume("hitl-send-reply-postgres");

if (!string.IsNullOrWhiteSpace(registry))
    postgres.WithImageRegistry(registry);

// One database for the product, one schema per owner: replies, notifications and wolverine
// (messaging). The Inbox service, the simulated email provider, has a database of its own: it is
// another system and shares nothing with the product. Each owner migrates its own tables on start.
var database = postgres.AddDatabase("hitl");
var inboxDatabase = postgres.AddDatabase("inbox-db", databaseName: "inbox");

// The customer's mail client: WebAssembly with no server of its own, so it reaches Mailpit's HTTP API
// and one route of the Agent API (its own ticket) from the browser. The ports are fixed (a static app cannot be told one chosen at run time), and
// Mailpit's API answers that origin only.
const string customerOrigin = "http://localhost:5110";
const int mailpitHttpPort = 8025;

// Where every email lives: the customers' to support and the replies to them. An SMTP server that keeps
// every email, with an HTTP API and its own UI.
var mailpit = builder.AddMailPit("mailpit", httpPort: mailpitHttpPort)
    .WithEnvironment("MP_API_CORS", customerOrigin);

var api = builder.AddDotnetProject("api", "../src/frontend/api/HitlSendReply.Api/HitlSendReply.Api.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithReference(mailpit)
    .WaitFor(mailpit)
    // The customer's mail client reads its own ticket and orders from the API: that origin only.
    .WithEnvironment("Customer__Origin", customerOrigin)
    .WithHttpHealthCheck("/health");

// The model key is a secret parameter, stored once in this project's user secrets:
//   dotnet user-secrets set "Parameters:openai-api-key" "sk-..." --project HitlSendReply.AppHost
// (or the environment variable Parameters__openai-api-key). It goes to the Agent API only, as Llm__ApiKey.
// Without it the agent is scripted (designed scenarios), so the app runs without a key and costs nothing.
var liveModel = !string.IsNullOrWhiteSpace(builder.Configuration["Parameters:openai-api-key"]);

if (liveModel)
    api.WithEnvironment("Llm__ApiKey", builder.AddParameter("openai-api-key", secret: true));

// The rest of the model settings (AgentModel, JudgeModel, Judge, Endpoint) are not secret: set them in
// this project's "Llm" section (appsettings.json, user secrets or Llm__* variables) and they are passed on.
foreach (var setting in builder.Configuration.GetSection("Llm").GetChildren())
{
    if (setting.Key != "ApiKey" && !string.IsNullOrWhiteSpace(setting.Value))
        api.WithEnvironment($"Llm__{setting.Key}", setting.Value);
}

// The secret the Inbox service signs each webhook call with, and the Agent API checks: generated on
// the first run and kept in this project's user secrets. Only the two of them get it.
var webhookSecret = builder.AddParameter(
    "webhook-secret", new GenerateParameterDefault { MinLength = 32, Special = false }, secret: true, persist: true);
api.WithEnvironment("Webhook__Secret", webhookSecret);

// The simulated email provider: it polls Mailpit for the support inbox (support@example.com) and
// hands each new email to the Agent API by its webhook.
// Without a model key the demo inbox is seeded: replies are scripted, so it costs nothing.
var inbox = builder.AddDotnetProject("inbox", "../src/external/HitlSendReply.Inbox/HitlSendReply.Inbox.csproj")
    .WithEnvironment("Mailbox__DemoSeed", liveModel ? "false" : "true")
    .WithEnvironment("Webhook__Secret", webhookSecret)
    .WithReference(inboxDatabase)
    .WaitFor(inboxDatabase)
    .WithReference(api)
    .WaitFor(api)
    .WithReference(mailpit)
    .WithEnvironment("Mailpit__ApiUrl", mailpit.GetEndpoint("http"))
    .WaitFor(mailpit)
    .WithHttpHealthCheck("/health");

// The support team's screens. No database: /api goes to the Agent API and /mailbox to the Inbox service.
builder.AddDotnetProject("web", "../src/frontend/web/HitlSendReply.Web/HitlSendReply.Web.csproj")
    .WithReference(api)
    .WaitFor(api)
    .WithReference(inbox)
    .WaitFor(inbox)
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health");

// Where a customer writes to support and reads the reply (launchSettings: customerOrigin).
builder.AddDotnetProject("customer", "../src/external/HitlSendReply.Customer/HitlSendReply.Customer.csproj")
    .WaitFor(mailpit)
    .WithExternalHttpEndpoints();

builder.Build().Run();
