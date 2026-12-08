using App.Application.Common.Abstractions;
using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Options;

namespace App.Infrastructure.Push;

/// Firebase Cloud Messaging: Android, and iOS too when the app uses the Firebase SDK.
/// A singleton: the Firebase app must be created exactly once per process.
internal sealed class FcmPushProvider : IPushProvider
{
    private readonly FirebaseMessaging _messaging;

    public FcmPushProvider(IOptions<PushOptions> options)
    {
        var credential = CredentialFactory
            .FromFile<ServiceAccountCredential>(options.Value.FcmServiceAccountFile!)
            .ToGoogleCredential();
        _messaging = FirebaseMessaging.GetMessaging(
            FirebaseApp.Create(new AppOptions { Credential = credential }, "push"));
    }

    public string Name => "fcm";

    public async Task<PushResult> SendAsync(string token, PushMessage message, CancellationToken ct)
    {
        try
        {
            await _messaging.SendAsync(new Message
            {
                Fid = token, // the app's Firebase Installation ID (FID), see below
                Notification = new Notification { Title = message.Title, Body = message.Body },
                Data = message.Data,
            }, ct);
            return PushResult.Sent;
        }
        catch (FirebaseMessagingException ex)
            when (ex.MessagingErrorCode is MessagingErrorCode.Unregistered or MessagingErrorCode.InvalidArgument)
        {
            return PushResult.InvalidToken; // uninstalled, or not a token at all
        }
    }
}