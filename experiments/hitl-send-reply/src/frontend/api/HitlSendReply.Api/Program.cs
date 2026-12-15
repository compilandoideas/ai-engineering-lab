using HitlSendReply.Common.Application;
using HitlSendReply.Common.Infrastructure;
using HitlSendReply.Common.Presentation.Endpoints;
using HitlSendReply.Common.Presentation.Exceptions;
using HitlSendReply.Modules.Replies.Infrastructure;
using HitlSendReply.Modules.Replies.Infrastructure.Extensions;
using Scalar.AspNetCore;

// Composition only: the common CQRS pipeline and event bus, then each module's use cases, adapters and endpoints.
var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// One assembly per module: its handlers and validators are scanned and decorated.
builder.Services.AddApplication([HitlSendReply.Modules.Replies.Application.AssemblyReference.Assembly]);
builder.Services.AddEndpoints(HitlSendReply.Modules.Replies.Presentation.AssemblyReference.Assembly);

// The event bus between modules; each module's Presentation holds the handlers of other modules' events.
builder.Services.AddInfrastructure([HitlSendReply.Modules.Replies.Presentation.AssemblyReference.Assembly]);

// Modules.
builder.Services.AddRepliesModule();

var app = builder.Build();

app.UseExceptionHandler();
app.MapDefaultEndpoints();
app.MapOpenApi();
app.MapEndpoints();

// Interactive API documentation over /openapi/v1.json, only in development: /scalar.
if (app.Environment.IsDevelopment())
{
    app.MapScalarApiReference();
}

app.Run();
