using App.Domain.Users;

namespace App.Application.Common.Abstractions;

/// Checks an ID token that Google / Apple signed and says whose it is.
public interface IExternalIdentityVerifier
{
    /// Null when the token is forged, expired or issued for another app.
    Task<ExternalIdentity?> VerifyAsync(LoginProvider provider, string idToken, CancellationToken ct);
}

public sealed record ExternalIdentity(
    string Subject,
    string? Email,
    bool EmailVerified,
    string? GivenName,
    string? FamilyName);