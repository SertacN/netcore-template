using App.Application.Common.Abstractions;
using App.Application.Common.Languages;
using Microsoft.Extensions.Caching.Hybrid;

namespace App.Application.Common.Emails;

/// A system mail to send: which template, to whom, with which values.
public sealed record TemplatedEmail(string To, string TemplateKey, IReadOnlyDictionary<string, string> Values);

/// Turns a TemplatedEmail into the mail itself: picks the text, fills it in, adds the HTML part.
public sealed class EmailComposer(IEmailTemplateStore store, HybridCache cache)
{
    public async Task<EmailMessage> ComposeAsync(TemplatedEmail email, string? language, CancellationToken ct)
    {
        var template = SystemEmailTemplates.Find(email.TemplateKey)
                       ?? throw new InvalidOperationException($"No system e-mail template '{email.TemplateKey}'.");

        // The panel's text in the asked language, its parent ("de-AT" → "de") or the default
        // language. Nothing saved: the built-in text, so the mail always goes out.
        var languages = LanguageTags.WithFallbacks(language, SystemEmailTemplates.DefaultLanguage);
        var saved = (await cache.GetOrCreateAsync(
            EmailTemplateCache.Key(template.Key, languages),
            (store, template.Key, languages),
            static async (state, token) =>
                new CachedEmailText(await state.store.FindAsync(state.Key, state.languages, token)),
            tags: [EmailTemplateCache.Tag],
            cancellationToken: ct)).Text;
        return Build(email.To, saved?.Subject ?? template.DefaultSubject, saved?.Body ?? template.DefaultBody,
            email.Values);
    }

    /// Fills a text and wraps it: also used for mails written in the panel (Section 13).
    public static EmailMessage Build(string to, string subject, string body, IReadOnlyDictionary<string, string> values)
    {
        var text = EmailPlaceholders.Fill(body, values);
        return new EmailMessage(to, EmailPlaceholders.Fill(subject, values), text, EmailLayout.ToHtml(text));
    }
}