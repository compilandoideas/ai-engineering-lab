using HitlSendReply.Common.Application;
using HitlSendReply.Common.Presentation.Exceptions;
using HitlSendReply.Modules.Replies.Application;
using HitlSendReply.Modules.Replies.Infrastructure;
using Scalar.AspNetCore;

// Composition only: the common CQRS pipeline, then each module's use cases, adapters and endpoints.
var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// One assembly per module: its handlers and validators are scanned and decorated.
builder.Services.AddApplication([HitlSendReply.Modules.Replies.Application.AssemblyReference.Assembly]);
builder.Services.AddEndpoints(HitlSendReply.Modules.Replies.Presentation.AssemblyReference.Assembly);

// Replies module.
builder.Services.AddRepliesApplication();
builder.Services.AddInfrastructure();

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
