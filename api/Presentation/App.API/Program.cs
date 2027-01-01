using App.API.Cli;
using App.API.Extensions;
using App.Application;
using App.Infrastructure;
using App.Persistence;
using Serilog;

// NEW: a CLI command's arguments are not configuration, so they are not passed on.
var builder = WebApplication.CreateBuilder(CliCommands.IsCommand(args) ? Array.Empty<string>() : args);

builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .WriteToOpenTelemetry(builder));

builder.AddObservability();

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddPersistence(builder.Configuration)
    .AddPresentation(builder.Configuration);

var app = builder.Build();

// NEW: run the command and exit, without starting the web server.
if (CliCommands.IsCommand(args))
    return await CliCommands.RunAsync(app, args);

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
    await app.MigrateDatabaseAsync();

app.UsePresentation();
await app.RunAsync();
return 0; // NEW