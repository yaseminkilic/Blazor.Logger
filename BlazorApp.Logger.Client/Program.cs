using BlazorApp.Logger.Client.Common;
using BlazorApp.Logger.Client.Interfaces;
using BlazorApp.Logger.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;
using Radzen;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddTransient<ClientHeaderHandler>();

builder.Services.AddHttpClient("server-api", client =>
{
    client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
})
.AddHttpMessageHandler<ClientHeaderHandler>();

builder.Services.AddRadzenComponents();
builder.Services.AddAuthorizationCore();

builder.Services.AddScoped<ClientLogService>();

await builder.Build().RunAsync();
