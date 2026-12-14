var builder = DistributedApplication.CreateBuilder(args);

// Where Postgres comes from. Docker Hub by default; set Postgres:Registry (for example
// mirror.gcr.io) where Docker Hub rate-limits anonymous pulls.
var registry = builder.Configuration["Postgres:Registry"];

var postgres = builder.AddPostgres("postgres").WithDataVolume("hitl-send-reply-postgres");
if (!string.IsNullOrWhiteSpace(registry))
{
    postgres.WithImageRegistry(registry);
}

var mailbox = postgres.AddDatabase("mailbox");

var api = builder.AddProject<Projects.HitlSendReply_Api>("api")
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

// Without a model key the demo inbox is seeded: replies are scripted, so it costs nothing.
builder.AddProject<Projects.HitlSendReply_Web>("web")
    .WithEnvironment("Mailbox__DemoSeed", liveModel ? "false" : "true")
    .WithReference(api)
    .WaitFor(api)
    .WithReference(mailbox)
    .WaitFor(mailbox)
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health");

builder.Build().Run();
