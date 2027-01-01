using System.Diagnostics;
using App.Application.Common.Observability;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Sinks.OpenTelemetry;

namespace App.API.Extensions;

/// Traces, metrics and logs, sent over OTLP to an OpenTelemetry Collector. Production: the server's
/// shared monitoring stack. Off when OpenTelemetry:Endpoint is empty (tests, a server without it).
public static class Observability
{
    public static WebApplicationBuilder AddObservability(this WebApplicationBuilder builder)
    {
        var settings = Settings.From(builder);
        if (settings is null)
            return builder;

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(settings.ServiceName, serviceVersion: settings.Version)
                .AddAttributes([new("deployment.environment.name", settings.Environment)]))
            .WithTracing(tracing => tracing
                .SetSampler(new ParentBasedSampler(new RequestsOnly()))
                // Docker and uptime checks ask for the health endpoint all day: not worth a trace each.
                .AddAspNetCoreInstrumentation(o =>
                    o.Filter = context => !context.Request.Path.StartsWithSegments("/api/v1/health"))
                .AddHttpClientInstrumentation() // calls to Expo, Google's keys...
                .AddNpgsql()) // every SQL command, as a child of its request
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation() // requests: count, duration, status code, route
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation() // memory, GC, thread pool, exceptions
                .AddMeter("Npgsql") // connection pool, command durations
                .AddMeter(AppMetrics.MeterName))
            .UseOtlpExporter(OtlpExportProtocol.Grpc, settings.Endpoint);

        return builder;
    }

    /// Logs go through Serilog, so its own sink sends them. The trace id of the current request goes
    /// along: Grafana jumps from a log line to its trace and back.
    public static LoggerConfiguration WriteToOpenTelemetry(this LoggerConfiguration logger,
        WebApplicationBuilder builder)
    {
        var settings = Settings.From(builder);
        if (settings is null)
            return logger;

        return logger.WriteTo.OpenTelemetry(o =>
        {
            o.Endpoint = settings.Endpoint.ToString();
            o.Protocol = OtlpProtocol.Grpc;
            o.ResourceAttributes = new Dictionary<string, object>
            {
                ["service.name"] = settings.ServiceName,
                ["service.version"] = settings.Version,
                ["deployment.environment.name"] = settings.Environment,
            };
        });
    }

    /// A trace starts only with a request to the API. Without this, every SQL command run outside a
    /// request (Hangfire polling its queue, the background loops) would be a trace of its own, every
    /// few seconds. Inside a request, everything is recorded as part of it.
    private sealed class RequestsOnly : Sampler
    {
        public override SamplingResult ShouldSample(in SamplingParameters parameters) =>
            new(parameters.Kind == ActivityKind.Server ? SamplingDecision.RecordAndSample : SamplingDecision.Drop);
    }

    private sealed record Settings(Uri Endpoint, string ServiceName, string Version, string Environment)
    {
        public static Settings? From(WebApplicationBuilder builder)
        {
            var section = builder.Configuration.GetSection("OpenTelemetry");
            var endpoint = section["Endpoint"];
            if (string.IsNullOrWhiteSpace(endpoint))
                return null;

            // The name tells the apps apart in Grafana: one stack serves every project on the server.
            var name = section["ServiceName"];
            var version = typeof(Observability).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
            return new Settings(new Uri(endpoint), string.IsNullOrWhiteSpace(name) ? "app" : name, version,
                builder.Environment.EnvironmentName.ToLowerInvariant());
        }
    }
}