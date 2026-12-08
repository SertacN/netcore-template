using System.Net.Http.Json;
using App.Application.Common.Abstractions;

namespace App.Infrastructure.Push;

/// Expo's push service: one HTTPS call, no SDK. The HttpClient comes from IHttpClientFactory.
internal sealed class ExpoPushProvider(HttpClient http) : IPushProvider
{
    public string Name => "expo";

    public async Task<PushResult> SendAsync(string token, PushMessage message, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("https://exp.host/--/api/v2/push/send",
            new { to = token, title = message.Title, body = message.Body, data = message.Data }, ct);
        response.EnsureSuccessStatusCode(); // 429 / 5xx: throw, the job is retried

        var ticket = (await response.Content.ReadFromJsonAsync<ExpoResponse>(ct))?.Data;
        if (ticket?.Status == "ok")
            return PushResult.Sent;
        if (ticket?.Details?.Error == "DeviceNotRegistered")
            return PushResult.InvalidToken;
        throw new InvalidOperationException($"Expo refused the message: {ticket?.Message}");
    }

    private sealed record ExpoResponse(ExpoTicket? Data);

    private sealed record ExpoTicket(string Status, string? Message, ExpoDetails? Details);

    private sealed record ExpoDetails(string? Error);
}