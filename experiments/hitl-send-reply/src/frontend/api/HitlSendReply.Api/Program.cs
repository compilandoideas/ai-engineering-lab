using HitlSendReply.Api;
using HitlSendReply.Contracts.Demo;
using HitlSendReply.Common.Application;
using HitlSendReply.Common.Infrastructure;
using HitlSendReply.Common.Presentation.Endpoints;
using HitlSendReply.Common.Presentation.Exceptions;
using HitlSendReply.Modules.Notifications.Infrastructure;
using HitlSendReply.Modules.Orders.Infrastructure;
using HitlSendReply.Modules.Replies.Infrastructure;
using HitlSendReply.Modules.Replies.Presentation.Tickets;
using Scalar.AspNetCore;

// Composition only: the common CQRS pipeline and event bus, then each module's use cases, adapters and endpoints.
var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddInboundWebhookLimit(builder.Configuration);

// The customer's mail client is a static app on another origin: it may read its own ticket (one
// GET route, see TicketsEndpoints) and nothing else. No origin configured: no cross-origin access.
var customerOrigin = builder.Configuration[CustomerCors.OriginKey];
builder.Services.AddCors(cors => cors.AddPolicy(CustomerCors.Policy, policy =>
{
    if (!string.IsNullOrWhiteSpace(customerOrigin))
        policy.WithOrigins(customerOrigin).WithMethods("GET");
}));

// One assembly per module: its handlers and validators are scanned and decorated.
builder.Services.AddApplication(
[
    HitlSendReply.Modules.Replies.Application.AssemblyReference.Assembly,
    HitlSendReply.Modules.Notifications.Application.AssemblyReference.Assembly,
    HitlSendReply.Modules.Orders.Application.AssemblyReference.Assembly,
]);
builder.Services.AddEndpoints(
    HitlSendReply.Modules.Replies.Presentation.AssemblyReference.Assembly,
    HitlSendReply.Modules.Orders.Presentation.AssemblyReference.Assembly);

// The event bus between modules (Wolverine, with its outbox and inbox in the "hitl" database when
// there is one); each module's Presentation holds the handlers of other modules' events.
builder.Services.AddInfrastructure(
    [
        HitlSendReply.Modules.Replies.Presentation.AssemblyReference.Assembly,
        HitlSendReply.Modules.Notifications.Presentation.AssemblyReference.Assembly,
    ],
    builder.Configuration.GetConnectionString(HitlSendReply.Modules.Replies.Infrastructure.DependencyInjection.DatabaseName));

// Modules. With the "hitl" connection string (from the AppHost) their stores are Postgres; without it, in memory.
// Notifications delivers the sent replies over SMTP to "mailpit" when the AppHost gives it.
builder.Services.AddRepliesModule(builder.Configuration);
builder.Services.AddNotificationsModule(builder.Configuration);
// Orders is the system of record: the customers and what they bought.
builder.Services.AddOrdersModule(builder.Configuration);

var app = builder.Build();

// Each module migrates its own schema on start (a larger app would run migrations as their own step)
// and closes what an earlier process left open.
await app.Services.PrepareRepliesDatabaseAsync();
await app.Services.PrepareNotificationsDatabaseAsync();
await app.Services.PrepareOrdersDatabaseAsync();

app.UseExceptionHandler();
// The API reference (/scalar, development only) loads its own scripts: no content policy there.
app.UseSecurityHeaders(unrestricted: "/scalar");
// Routing first, explicitly: what follows decides by the route the request was matched to.
app.UseRouting();
app.UseCors();
app.UseRateLimiter();
app.UseInboundWebhookGuard();
app.MapDefaultEndpoints();
app.MapOpenApi();
app.MapEndpoints();

// Interactive API documentation over /openapi/v1.json, only in development: /scalar.
if (app.Environment.IsDevelopment())
{
    app.MapScalarApiReference();

    // Back to the sample data, for a demo. Only in development, and only with its header: a custom
    // header makes the browser ask first, and no other site is allowed to.
    app.MapPost(DemoReset.ApiRoute, async (HttpRequest request, IServiceProvider services, CancellationToken cancellationToken) =>
    {
        if (request.Headers[DemoReset.Header] != DemoReset.HeaderValue)
            return Results.BadRequest();

        await services.ResetRepliesDatabaseAsync(cancellationToken);
        await services.ResetNotificationsDatabaseAsync(cancellationToken);
        await services.ResetOrdersDatabaseAsync(cancellationToken);
        return Results.NoContent();
    }).ExcludeFromDescription();
}

await app.RunAsync();
