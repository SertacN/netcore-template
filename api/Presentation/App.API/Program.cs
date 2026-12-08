using App.API.Extensions;
using App.Application;
using App.Infrastructure;
using App.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services));

// Every layer registers its own services; this file only puts them together.
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddPersistence(builder.Configuration)
    .AddPresentation(builder.Configuration);

var app = builder.Build();

// Development only (see appsettings.Development.json). Production runs migrations
// once, as a deploy step: `dotnet App.API.dll migrate` (chapter 12).
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
    await app.MigrateDatabaseAsync();

app.UsePresentation();
await app.RunAsync();