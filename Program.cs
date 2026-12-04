using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SiteJeuxVideos;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
await builder.Build().RunAsync();
