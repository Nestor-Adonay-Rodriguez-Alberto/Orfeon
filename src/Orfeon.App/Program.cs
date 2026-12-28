using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Orfeon.App;
using Orfeon.App.Servicios;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

builder.Services.AddScoped<CatalogoServicio>();
builder.Services.AddScoped<AccesoServicio>();
builder.Services.AddScoped<EstadoLista>();
builder.Services.AddScoped<DescargasServicio>();

await builder.Build().RunAsync();
