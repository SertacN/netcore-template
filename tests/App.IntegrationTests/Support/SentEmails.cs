using System.Collections.Concurrent;
using App.Application.Common.Abstractions;

namespace App.IntegrationTests.Support;

/// Stands in for the mail server: keeps the mails, so a test can read the link in one.
public sealed class SentEmails : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public Task SendAsync(EmailMessage message, CancellationToken ct)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public IReadOnlyList<EmailMessage> To(string address) => _sent.Where(m => m.To == address).ToList();

    /// The token in the link of the last mail to this address ("...?token=abc").
    public string LastTokenTo(string address)
    {
        var text = To(address)[^1].TextBody;
        var start = text.IndexOf("?token=", StringComparison.Ordinal) + "?token=".Length;
        var token = new string(text[start..].TakeWhile(c => !char.IsWhiteSpace(c)).ToArray());
        return Uri.UnescapeDataString(token);
    }
}