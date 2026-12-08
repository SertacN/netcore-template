using App.Application.Common.Abstractions;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Push;

/// Development only: "sends" by writing to the log, so the whole flow works without a phone.
internal sealed class LogPushProvider(ILogger<LogPushProvider> logger) : IPushProvider
{
    public string Name => "log";

    public Task<PushResult> SendAsync(string token, PushMessage message, CancellationToken ct)
    {
        logger.LogInformation("PUSH to {Token}: {Title} {@Data}", token, message.Title, message.Data);
        return Task.FromResult(PushResult.Sent);
    }
}