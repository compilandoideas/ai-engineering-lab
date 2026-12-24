using HitlSendReply.Customer;
using HitlSendReply.Customer.Mail;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Mailpit's HTTP API, straight from the browser: a browser has no SMTP. Mailpit answers this origin
// only (its --api-cors, set in the AppHost), at a fixed port, because a static app reads its settings
// from wwwroot/appsettings.json and cannot be told a port chosen at run time.
var mailpit = builder.Configuration["Mailpit:ApiUrl"]
    ?? throw new InvalidOperationException("Mailpit:ApiUrl is missing in wwwroot/appsettings.json.");
builder.Services.AddHttpClient<MailpitClient>(http => http.BaseAddress = new Uri(mailpit));

// The Agent API, for one thing only: the ticket and orders of the address the customer writes from.
// The API answers this origin on that route alone (its CORS policy, set in the AppHost).
var api = builder.Configuration["Api:Url"]
    ?? throw new InvalidOperationException("Api:Url is missing in wwwroot/appsettings.json.");
builder.Services.AddHttpClient<TicketClient>(http => http.BaseAddress = new Uri(api));

await builder.Build().RunAsync();
