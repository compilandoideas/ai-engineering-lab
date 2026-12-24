using HitlSendReply.Web.Client.Api;
using HitlSendReply.Web.Client.Mailbox;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddMudServices();

// Typed clients, as on the server. Relative base address: the browser calls its own server, which
// forwards /api to the Agent API and answers /mailbox itself. A handler every client needs (a
// session that expired, say) goes once in ConfigureHttpClientDefaults.
var server = new Uri(builder.HostEnvironment.BaseAddress);
builder.Services.AddHttpClient<AgentApiClient>(http => http.BaseAddress = server);
builder.Services.AddHttpClient<MailboxClient>(http => http.BaseAddress = server);
builder.Services.AddHttpClient<OrdersApiClient>(http => http.BaseAddress = server);

await builder.Build().RunAsync();
