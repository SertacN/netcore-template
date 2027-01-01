using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using App.API.Auth;
using App.API.BackgroundServices;
using App.API.Common;
using App.API.Realtime;
using App.Application.Common.Abstractions;
using App.Persistence;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.SignalR;

namespace App.API.Extensions;

public static class PresentationServices
{
    public static IServiceCollection AddPresentation(this IServiceCollection services, IConfiguration configuration)
    {
        // Enums travel as "published", never as 1.
        var enumsAsStrings = new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false);
        services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(enumsAsStrings));

        // The OpenAPI document reads these options, not the ones above: without it Scalar shows enums as numbers.
        services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(enumsAsStrings));

        // Every error response, wherever it comes from, carries "code" and "traceId".
        services.AddProblemDetails(o => o.CustomizeProblemDetails = context =>
        {
            var code = context.ProblemDetails is HttpValidationProblemDetails
                ? "validation_error"
                : DefaultCode(context.ProblemDetails.Status);
            context.ProblemDetails.Extensions.TryAdd("code", code);
            // The request's trace id, the same one the logs and Tempo carry: search it to find the request.
            // Set, not TryAdd: ASP.NET Core adds its own longer form ("00-<trace id>-<span id>-01") first.
            context.ProblemDetails.Extensions["traceId"] =
                Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;
        });
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddOpenApi();
        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

        services.AddSignalR();
        services.AddSingleton<IUserIdProvider, SubClaimUserIdProvider>();
        services.AddSingleton<IRealtimeNotifier, SignalRNotifier>();
        services.AddHostedService<PeriodicCleanup>();
        services.AddHostedService<DueReminderDispatcher>(); // reminders: .NET's own background loop
        services.AddHttpContextAccessor();
        services.AddSingleton<IRequestLanguage, HttpRequestLanguage>();

        services.AddAppAuthentication();
        services.AddAppRateLimiting();

        // Credentials + a wildcard origin is refused by browsers, so empty = same-origin only.
        var origins = (configuration["Cors:AllowedOrigins"] ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        services.AddCors(o => o.AddDefaultPolicy(policy =>
        {
            if (origins.Length > 0)
                policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
        }));

        // How many proxies stand in front of the API: 0 = none, 1 = Traefik, 2 = Cloudflare + Traefik.
        // Each one adds an address to the END of X-Forwarded-For, so only that many are read, from the
        // end; anything before them was written by the client. At 0 the headers are ignored.
        // The known lists are cleared because the proxy's address in the Docker network can change:
        // the API must not be reachable except through the proxy.
        var proxyHops = configuration.GetValue<int>("Proxy:Hops");
        if (proxyHops > 0)
        {
            services.Configure<ForwardedHeadersOptions>(o =>
            {
                o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                o.ForwardLimit = proxyHops;
                o.KnownIPNetworks.Clear();
                o.KnownProxies.Clear();
            });
        }

        return services;
    }

    private static string DefaultCode(int? status) => status switch
    {
        400 => "bad_request",
        401 => "unauthorized",
        403 => "forbidden",
        404 => "not_found",
        405 => "method_not_allowed",
        409 => "conflict",
        413 => "payload_too_large",
        415 => "unsupported_media_type",
        429 => "too_many_requests",
        _ => "internal_server_error",
    };
}