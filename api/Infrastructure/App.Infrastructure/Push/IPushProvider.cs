using App.Application.Common.Abstractions;

namespace App.Infrastructure.Push;

/// One push service. Internal: Application only ever sees IPushGateway.
internal interface IPushProvider
{
    string Name { get; } // the "provider" value stored with each device
    Task<PushResult> SendAsync(string token, PushMessage message, CancellationToken ct);
}