namespace App.Infrastructure.Push;

/// Only the services configured here exist. A device of any other provider is refused.
public sealed class PushOptions
{
    public const string SectionName = "Push";

    public bool EnableLogProvider { get; init; } // Development: writes messages to the log
    public string? FcmServiceAccountFile { get; init; } // path to the Firebase service account JSON
    public bool ExpoEnabled { get; init; }
    public string? ExpoAccessToken { get; init; } // optional; only if "enhanced security" is on in Expo
}