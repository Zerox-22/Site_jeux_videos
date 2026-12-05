using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SiteJeuxVideos;
using SiteJeuxVideos.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.Services.AddScoped(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(10) });
builder.Services.AddScoped<CompteurVisites>();
builder.Services.AddScoped<Authentification>();
await builder.Build().RunAsync();
