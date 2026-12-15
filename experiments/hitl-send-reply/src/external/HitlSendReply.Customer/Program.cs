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

await builder.Build().RunAsync();
