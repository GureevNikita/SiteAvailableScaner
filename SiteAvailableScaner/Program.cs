using System.Text.Json.Serialization;
using SiteAvailableScaner;
using SiteAvailableScaner.Endpoints;
using SiteAvailableScanner.Infrastructure;
using DotNetEnv;

var envPath = Path.Combine(
    Directory.GetCurrentDirectory(),
    ".env");

if (!File.Exists(envPath))
{
    throw new FileNotFoundException(
        $"Environment file not found: {envPath}");
}

Env.Load(envPath);

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddDomain()
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services.AddHostedService<MonitorCheckWorker>();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();
await DatabaseInitializer.InitializeAsync(app.Services.GetRequiredService<SqliteConnectionFactory>());

app.MapUserEndpoints();
app.MapMonitorEndpoints();

app.Run();