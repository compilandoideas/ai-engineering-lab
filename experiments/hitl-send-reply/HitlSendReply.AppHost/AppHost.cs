var builder = DistributedApplication.CreateBuilder(args);

// Where Postgres comes from. Docker Hub by default; set Postgres:Registry (for example
// mirror.gcr.io) where Docker Hub rate-limits anonymous pulls.
var registry = builder.Configuration["Postgres:Registry"];

var postgres = builder.AddPostgres("postgres").WithDataVolume("hitl-send-reply-postgres");
if (!string.IsNullOrWhiteSpace(registry))
{
    postgres.WithImageRegistry(registry);
}

// One database for the product, one schema per owner: replies, notifications and wolverine
// (messaging). The Inbox service, the simulated email provider, has a database of its own: it is
// another system and shares nothing with the product. Each owner migrates its own tables on start.
var database = postgres.AddDatabase("hitl");
var inboxDatabase = postgres.AddDatabase("inbox-db", databaseName: "inbox");

// Where replies are delivered: an SMTP server that keeps every email and shows it in its own UI.
var mailpit = builder.AddMailPit("mailpit");

var api = builder.AddProject<Projects.HitlSendReply_Api>("api")
    .WithReference(database)
    .WaitFor(database)
    .WithReference(mailpit)
    .WaitFor(mailpit)
    .WithHttpHealthCheck("/health");

// The model key is a secret parameter, stored once in this project's user secrets:
//   dotnet user-secrets set "Parameters:openai-api-key" "sk-..." --project HitlSendReply.AppHost
// (or the environment variable Parameters__openai-api-key). It goes to the Agent API only, as Llm__ApiKey.
// Without it the agent is scripted (designed scenarios), so the app runs without a key and costs nothing.
var liveModel = !string.IsNullOrWhiteSpace(builder.Configuration["Parameters:openai-api-key"]);
if (liveModel)
{
    api.WithEnvironment("Llm__ApiKey", builder.AddParameter("openai-api-key", secret: true));
}

// The rest of the model settings (AgentModel, JudgeModel, Judge, Endpoint) are not secret: set them in
// this project's "Llm" section (appsettings.json, user secrets or Llm__* variables) and they are passed on.
foreach (var setting in builder.Configuration.GetSection("Llm").GetChildren())
{
    if (setting.Key != "ApiKey" && !string.IsNullOrWhiteSpace(setting.Value))
    {
        api.WithEnvironment($"Llm__{setting.Key}", setting.Value);
    }
}

// The simulated email provider: it polls Mailpit for the support inbox (support@example.com) and
// hands each new email to the Agent API by its webhook.
// Without a model key the demo inbox is seeded: replies are scripted, so it costs nothing.
var inbox = builder.AddProject<Projects.HitlSendReply_Inbox>("inbox")
    .WithEnvironment("Mailbox__DemoSeed", liveModel ? "false" : "true")
    .WithReference(inboxDatabase)
    .WaitFor(inboxDatabase)
    .WithReference(api)
    .WaitFor(api)
    .WithReference(mailpit)
    .WithEnvironment("Mailpit__ApiUrl", mailpit.GetEndpoint("http"))
    .WaitFor(mailpit)
    .WithHttpHealthCheck("/health");

// The screens. No database: /api goes to the Agent API, /mailbox to the Inbox service, and a
// composed email goes by SMTP to Mailpit, as a customer's would.
builder.AddProject<Projects.HitlSendReply_Web>("web")
    .WithReference(mailpit)
    .WaitFor(mailpit)
    .WithReference(api)
    .WaitFor(api)
    .WithReference(inbox)
    .WaitFor(inbox)
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health");

builder.Build().Run();
