using App.Application.Common.Abstractions;

namespace App.Infrastructure.Push;

internal sealed class PushGateway(IEnumerable<IPushProvider> providers) : IPushGateway
{
    private readonly Dictionary<string, IPushProvider> _providers = providers.ToDictionary(p => p.Name);

    public bool Supports(string provider) => _providers.ContainsKey(provider);

    // A service switched off after devices registered with it: throw, so the devices are kept
    // (InvalidToken would delete them) and the failure shows up in the delivery row.
    public Task<PushResult> SendAsync(string provider, string token, PushMessage message, CancellationToken ct) =>
        _providers.TryGetValue(provider, out var p)
            ? p.SendAsync(token, message, ct)
            : throw new InvalidOperationException($"Push provider '{provider}' is not configured.");
}