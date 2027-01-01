namespace App.Application.Common.Emails;

/// The panel's texts are read on every mail but change rarely: they are cached, and every save
/// or delete drops all of them by their tag.
internal static class EmailTemplateCache
{
    public const string Tag = "email-templates";

    public static string Key(string templateKey, IReadOnlyList<string> languages) =>
        $"email-template:{templateKey}:{string.Join(',', languages)}";
}

/// "Nothing saved" is an answer worth caching too, so the text goes in a wrapper.
internal sealed record CachedEmailText(EmailText? Text);