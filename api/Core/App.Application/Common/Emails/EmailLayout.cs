using System.Net;
using System.Text.RegularExpressions;

namespace App.Application.Common.Emails;

/// Turns a plain-text body into the mail's HTML part. The look lives here, in one place: every
/// template, built-in or written in the panel, goes out in the same frame. Change the frame
/// (logo, colours) here.
public static partial class EmailLayout
{
    [GeneratedRegex(@"\n{2,}")]
    private static partial Regex BlankLines();

    [GeneratedRegex(@"https?://[^\s<]+")]
    private static partial Regex Url();

    public static string ToHtml(string text)
    {
        // Escaped first: a name like "<b>Ada</b>" stays text and cannot add markup to the mail.
        var encoded = WebUtility.HtmlEncode(text.Trim().ReplaceLineEndings("\n"));
        var paragraphs = BlankLines().Split(encoded).Select(p =>
            $"""<p style="margin:0 0 16px">{Url().Replace(p, m => $"""<a href="{m.Value}">{m.Value}</a>""").Replace("\n", "<br>")}</p>""");

        return $"""
                <!doctype html>
                <html>
                <body style="margin:0;padding:24px;background:#f4f4f5;font-family:-apple-system,Segoe UI,Roboto,Helvetica,Arial,sans-serif">
                <div style="max-width:560px;margin:0 auto;background:#ffffff;border-radius:12px;padding:32px;font-size:15px;line-height:1.6;color:#18181b">
                {string.Concat(paragraphs)}
                </div>
                </body>
                </html>
                """;
    }
}