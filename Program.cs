using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SiteJeuxVideos;
using SiteJeuxVideos.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.Services.AddScoped(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(10) });
builder.Services.AddScoped<CompteurVisites>();
await builder.Build().RunAsync();
