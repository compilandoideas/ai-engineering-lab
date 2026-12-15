using HitlSendReply.Web.Components;
using HitlSendReply.Web.Mailbox;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddRazorComponents().AddInteractiveWebAssemblyComponents();
builder.Services.AddHttpForwarderWithServiceDiscovery();

// The Agent API, found by service discovery ("https+http://api": the "api" resource in the AppHost).
var agentApi = builder.Configuration["AgentApi:BaseUrl"]
    ?? throw new InvalidOperationException("AgentApi:BaseUrl is not configured.");

// The Inbox service (the simulated email provider): the screen's /mailbox calls go there.
var inbox = builder.Configuration["Inbox:BaseUrl"]
    ?? throw new InvalidOperationException("Inbox:BaseUrl is not configured.");

// "Send as a customer": an email over SMTP to the mail server, which the Inbox service polls.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<CustomerMailer>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseAntiforgery();
app.MapStaticAssets();

app.MapDefaultEndpoints();

// The browser only talks to this server. Every /api call is forwarded to the Agent API.
// BFF later: add the user's access token here (a request transform on this forwarder) and the
// browser never holds it. Nothing else in the client or the API changes.
app.MapForwarder("/api/{**catch-all}", agentApi);
// The inbox screen reads the support inbox, which the Inbox service owns. Composing is the one
// mailbox call answered here: it sends the email by SMTP, as a customer would.
app.MapComposeEndpoint();
app.MapForwarder("/mailbox/{**catch-all}", inbox);

app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(HitlSendReply.Web.Client._Imports).Assembly);

app.Run();
