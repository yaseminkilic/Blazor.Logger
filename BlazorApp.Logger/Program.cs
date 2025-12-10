using BlazorApp.Logger.Client.Common;
using BlazorApp.Logger.Client.Entities;
using BlazorApp.Logger.Client.Interfaces;
using BlazorApp.Logger.Client.Logger;
using BlazorApp.Logger.Client.Services;
using BlazorApp.Logger.Components;
using BlazorApp.Logger.Components.Db;
using BlazorApp.Logger.Hub;
using BlazorApp.Logger.Logger;
using BlazorApp.Logger.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.EntityFrameworkCore;
using Radzen;
using Serilog;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

builder.Logging.ClearProviders();

var serilogPath = Path.Combine(builder.Environment.ContentRootPath, "serilogs");
Directory.CreateDirectory(serilogPath);
builder.Host.UseSerilog((ctx, lc) =>
{
    lc.MinimumLevel.Debug()
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File($"{serilogPath}/log-.txt", rollingInterval: RollingInterval.Day);
        //.WriteTo.Seq("http://localhost:5341"); // Seq endpoint
});


builder.Services.AddTransient<ClientHeaderHandler>();

builder.Services.AddHttpClient("server-api").AddHttpMessageHandler<ClientHeaderHandler>();

builder.Services.AddHttpClient();

builder.Services.AddDbContextFactory<LogDbContext>(options =>
{
    options.UseSqlite("Data Source=logs.db");
    // options.UseSqlServer(builder.Configuration.GetConnectionString("LogsDb"));
});

SQLitePCL.Batteries.Init();

builder.Services.AddControllers()
    .AddJsonOptions(opt =>
    {
        opt.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        opt.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
    });

builder.Services.AddSignalR();

builder.Services.AddRadzenComponents();

var logPath = Path.Combine(builder.Environment.ContentRootPath, "logs");
Directory.CreateDirectory(logPath); // yoksa otomatik oluþtur
builder.Services.AddSingleton<FileSink>(_ => new FileSink(logPath, "*.log"));

builder.Services.AddSingleton<SerilogSink>(_ => new SerilogSink(serilogPath, "*.log"));

builder.Services.AddSingleton<InMemorySink>();
builder.Services.AddSingleton<DatabaseSink>();

// builder.Services.AddSingleton<ILogSink, SerilogSink>();
builder.Services.AddSingleton<ILogSink>(sp => sp.GetRequiredService<InMemorySink>());
builder.Services.AddSingleton<ILogSink>(sp => sp.GetRequiredService<FileSink>());
builder.Services.AddSingleton<ILogSink>(sp => sp.GetRequiredService<DatabaseSink>());
builder.Services.AddSingleton<ILogSink>(sp => sp.GetRequiredService<SerilogSink>());


builder.Services.AddSingleton<LogPipeline>();
builder.Services.AddHostedService<LogWorker>();
builder.Services.AddScoped<LogService>();

builder.Services.AddScoped<AuthenticationStateProvider, ServerAuthenticationStateProvider>();
builder.Services.AddCascadingAuthenticationState();

/* Client Services */
builder.Services.AddScoped<ClientLogService>();

var app = builder.Build();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStaticFiles();
app.UseAntiforgery();
app.MapControllers();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(BlazorApp.Logger.Client._Imports).Assembly);

app.MapHub<LogHub>("/loghub");
app.UseMiddleware<CorrelationMiddleware>();

app.Run();
