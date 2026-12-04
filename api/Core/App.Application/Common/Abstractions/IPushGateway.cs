namespace App.Application.Common.Abstractions;

public sealed record PushMessage(string Title, string? Body, IReadOnlyDictionary<string, string> Data);

public enum PushResult
{
    Sent,
    InvalidToken, // the app was removed or the token expired: forget this device
}

/// One door to every push service. Which ones exist (FCM, APNs, Expo...) is Infrastructure's business.
public interface IPushGateway
{
    bool Supports(string provider);

    /// Throws on a temporary failure (the service is down), so the calling job is retried.
    Task<PushResult> SendAsync(string provider, string token, PushMessage message, CancellationToken ct);
}