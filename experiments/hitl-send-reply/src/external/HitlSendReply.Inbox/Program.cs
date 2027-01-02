using HitlSendReply.Inbox.Ingestion;
using HitlSendReply.Inbox.Mailbox;
using HitlSendReply.Inbox.Seeding;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Http.Resilience;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// The Agent API, found by service discovery ("https+http://api": the "api" resource in the AppHost).
var agentApi = builder.Configuration["AgentApi:BaseUrl"]
    ?? throw new InvalidOperationException("AgentApi:BaseUrl is not configured.");

// The support inbox, in this service's own database "inbox" (Aspire resource "inbox-db", schema "mailbox").
builder.AddNpgsqlDbContext<MailboxDbContext>("inbox-db", configureDbContextOptions: options =>
    options.UseNpgsql(npgsql => npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, MailboxDbContext.Schema)));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<MailboxService>();
builder.Services.AddHostedService<PendingReplyTracker>();

// Inbound email: the mail server (Mailpit) is polled; each new message is saved once by Message-ID,
// marked read and handed to the agent. Mailpit's API URL comes from the AppHost as Mailpit:ApiUrl.
var mailpitApi = builder.Configuration["Mailpit:ApiUrl"]
    ?? throw new InvalidOperationException("Mailpit:ApiUrl is not configured.");
builder.Services.AddOptions<IngestionOptions>().BindConfiguration(IngestionOptions.SectionName);
builder.Services.AddHttpClient<IMailboxSource, MailpitMailboxSource>(http => http.BaseAddress = new Uri(mailpitApi));
builder.Services.AddSingleton<IngestionFailures>();
builder.Services.AddScoped<InboxIngestion>();
builder.Services.AddHostedService<MailboxPoller>();

// The demo customers write by SMTP to the same mail server.
builder.Services.AddSingleton<DemoMailer>();
builder.Services.AddSingleton<DemoMailboxSeeder>();
builder.Services.AddHostedService(services => services.GetRequiredService<DemoMailboxSeeder>());
builder.Services.AddHttpClient(DemoMailbox.MailServerClient, http => http.BaseAddress = new Uri(mailpitApi));
// /health: the database is checked by AddNpgsqlDbContext; this adds the mail server.
builder.Services.AddHealthChecks().AddCheck<MailServerHealthCheck>("mail-server", tags: ["ready"]);
builder.Services.AddHttpClient<IRunStatusReader, RunStatusReader>(http => http.BaseAddress = new Uri(agentApi));
// Replaces the default resilience handler for this client only (the API is experimental in
// Microsoft.Extensions.Http.Resilience 10.x, hence the pragma).
#pragma warning disable EXTEXP0001
builder.Services.AddHttpClient<IInboundEmailNotifier, WebhookInboundEmailNotifier>(http => http.BaseAddress = new Uri(agentApi))
    .RemoveAllResilienceHandlers()
    .AddStandardResilienceHandler(options =>
    {
        // The webhook answers 202 as soon as the run is registered (the agent drafts in the
        // background), so a slow answer means the API is not there: fail fast, keep the email as
        // NotifyFailed and let Retry hand it over. One retry is safe: the API is idempotent by EmailId.
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(5);
        options.Retry.MaxRetryAttempts = 1;
        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(10);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(12);
    });
#pragma warning restore EXTEXP0001

// "Write as a customer" sends a real email that starts a run: so many a minute, then 429.
builder.Services.AddRateLimiter(limiter =>
{
    limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    limiter.AddFixedWindowLimiter(MailboxEndpoints.SendRateLimit, window =>
    {
        window.PermitLimit = builder.Configuration.GetValue("RateLimits:SentEmailsPerMinute", 30);
        window.Window = TimeSpan.FromMinutes(1);
        window.QueueLimit = 0;
    });
});

var app = builder.Build();

// The mailbox tables, migrated on start. A larger app would run migrations as their own step.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<MailboxDbContext>().Database.MigrateAsync();
}

app.UseSecurityHeaders();
app.UseRateLimiter();
app.MapDefaultEndpoints();
app.MapMailboxEndpoints();

// Back to the demo emails, for a demo. Only in development.
if (app.Environment.IsDevelopment())
    app.MapDemoMailboxEndpoints();

app.Run();
