using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using TaskKeep.Web;
using TaskKeep.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// One shared game for the whole app.
builder.Services.AddSingleton<GameService>();

var host = builder.Build();

// Load the saved town (if any) before the first page is shown.
await host.Services.GetRequiredService<GameService>().LoadAsync();

await host.RunAsync();