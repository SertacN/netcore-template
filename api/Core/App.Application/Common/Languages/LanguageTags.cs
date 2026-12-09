using System.Globalization;
using System.Text.RegularExpressions;

namespace App.Application.Common.Languages;

/// BCP 47 language tags: "tr", "en-GB". WHICH languages a product offers is the frontend's
/// call: the backend only refuses what is not a language, and carries the rest along.
public static partial class LanguageTags
{
    // Hyphens only: "tr-TR", never "tr_TR".
    [GeneratedRegex("^[A-Za-z0-9-]+$")]
    private static partial Regex Shape();

    /// .NET's own culture catalog (ICU) knows every real tag; "asdf" is not one.
    public static bool IsValid(string? tag)
    {
        if (string.IsNullOrEmpty(tag) || !Shape().IsMatch(tag))
            return false;
        try
        {
            CultureInfo.GetCultureInfo(tag, predefinedOnly: true);
            return true;
        }
        catch (CultureNotFoundException)
        {
            return false;
        }
    }

    /// The canonical casing: "EN-gb" → "en-GB", "TR" → "tr".
    public static string Normalize(string tag) => CultureInfo.GetCultureInfo(tag).Name;

    /// The tags to try, most specific first: "de-AT" → "de-AT", "de", then the fallback.
    public static IReadOnlyList<string> WithFallbacks(string? tag, string fallback)
    {
        var tags = new List<string>();
        if (IsValid(tag))
            for (var culture = CultureInfo.GetCultureInfo(tag!); culture.Name.Length > 0; culture = culture.Parent)
                tags.Add(culture.Name);
        if (!tags.Contains(fallback))
            tags.Add(fallback);
        return tags;
    }
}