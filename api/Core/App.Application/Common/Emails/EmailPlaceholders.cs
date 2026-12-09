using System.Text.RegularExpressions;

namespace App.Application.Common.Emails;

/// {{name}}-style placeholders: finding, checking and filling them.
public static partial class EmailPlaceholders
{
    [GeneratedRegex(@"\{\{\s*([A-Za-z][A-Za-z0-9]*)\s*\}\}")]
    private static partial Regex Pattern();

    public static HashSet<string> Find(string text) =>
        Pattern().Matches(text).Select(m => m.Groups[1].Value).ToHashSet(StringComparer.Ordinal);

    /// What is wrong with a template's text; empty when nothing is. "unknown_variable:nmae" for a
    /// placeholder the template does not offer, "missing_variable:link" for a required one left out.
    public static IReadOnlyList<string> Check(string subject, string body, IReadOnlyList<EmailVariable> variables)
    {
        var offered = variables.Select(v => v.Key).ToHashSet(StringComparer.Ordinal);
        var used = Find(subject);
        used.UnionWith(Find(body));
        var inBody = Find(body);

        return
        [
            .. used.Where(key => !offered.Contains(key)).Order().Select(key => $"unknown_variable:{key}"),
            .. variables.Where(v => v.Required && !inBody.Contains(v.Key)).Select(v => $"missing_variable:{v.Key}"),
        ];
    }

    /// A placeholder without a value stays as written: a typo shows up instead of vanishing.
    public static string Fill(string text, IReadOnlyDictionary<string, string> values) =>
        Pattern().Replace(text, m => values.TryGetValue(m.Groups[1].Value, out var value) ? value : m.Value);

    /// The value of {{name}}: the name when there is one, otherwise the address before "@"
    /// ("ali.yilmaz"), so a greeting never reads "Hello ,". The name is optional (User.Name).
    public static string NameOrMailbox(string? name, string email) =>
        string.IsNullOrWhiteSpace(name) ? email.Split('@')[0] : name;
}