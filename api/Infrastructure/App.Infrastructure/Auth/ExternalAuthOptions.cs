namespace App.Infrastructure.Auth;

public sealed class ExternalAuthOptions
{
    public const string SectionName = "ExternalAuth";

    /// Comma-separated OAuth client ids whose tokens we accept. Empty = that provider is off.
    /// Google: the web, iOS and Android client ids. Apple: the Services ID and the app's bundle id.
    public string GoogleClientIds { get; init; } = "";

    public string AppleClientIds { get; init; } = "";
}