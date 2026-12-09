using HitlSendReply.Modules.Replies.Application;
using HitlSendReply.Modules.Replies.Infrastructure;
using HitlSendReply.Modules.Replies.Presentation.Exceptions;
using Scalar.AspNetCore;

// Composition only: the use cases (Application), their adapters (Infrastructure) and the endpoints (Presentation).
var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddApplication([typeof(ApplicationConfiguration).Assembly]);
builder.Services.AddInfrastructure();
builder.Services.AddEndpoints(typeof(RunEndpoints).Assembly);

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
