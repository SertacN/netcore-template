using System.Diagnostics.Metrics;

namespace App.Application.Common.Observability;

/// The app's own numbers, next to the ones ASP.NET Core and .NET report by themselves.
/// Prometheus turns the dots into underscores and adds "_total": app_reminders_dispatched_total.
public static class AppMetrics
{
    public const string MeterName = "App";

    private static readonly Meter Meter = new(MeterName);

    public static readonly Counter<long> SignUps =
        Meter.CreateCounter<long>("app.auth.sign_ups", "{sign_up}", "Accepted sign-up requests");

    public static readonly Counter<long> RemindersDispatched =
        Meter.CreateCounter<long>("app.reminders.dispatched", "{reminder}", "Reminders that came due");
}