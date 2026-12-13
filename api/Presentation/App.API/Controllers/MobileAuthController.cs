using App.API.Auth;
using App.API.Common;
using App.Application.Features.Auth;
using App.Application.Features.Auth.Guests;
using App.Application.Features.Auth.Lifecycle;
using App.Application.Features.Auth.Profile;
using App.Application.Features.Auth.Registration;
using App.Application.Features.Auth.Session;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace App.API.Controllers;

/// A device has no cookie jar: the pair travels in the body and the app keeps it
/// (the refresh token in the Keychain / Keystore). Same handlers, same rotation, no cookies.
/// This is the ONLY place tokens appear in a response body.
/// Register, resend-verification, forgot-password, reset-password, me/suspend and me/delete
/// return no tokens: mobile apps call the AuthController ones.
/// verify-email, login and external take the app's guest refresh token as "guestRefreshToken".
[Route("api/v1/auth/mobile")]
public sealed class MobileAuthController : ApiControllerBase
{
    [HttpPost("guest")]
    [EnableRateLimiting(RateLimitPolicies.Guest)]
    public async Task<ActionResult<MobileSessionResponse>> Guest(CancellationToken ct) =>
        MobileSessionResponse.From(await Sender.Send(new CreateGuestCommand(), ct));

    // The mailed link opens the app (a universal / app link), which posts the token here.
    [HttpPost("verify-email")]
    [EnableRateLimiting(RateLimitPolicies.MailLinks)]
    public async Task<ActionResult<MobileSessionResponse>>
        VerifyEmail(VerifyEmailCommand command, CancellationToken ct) =>
        MobileSessionResponse.From(await Sender.Send(command, ct));

    [HttpPost("reactivate")]
    [EnableRateLimiting(RateLimitPolicies.MailLinks)]
    public async Task<ActionResult<MobileSessionResponse>> Reactivate(ReactivateAccountCommand command,
        CancellationToken ct) =>
        MobileSessionResponse.From(await Sender.Send(command, ct));

    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<MobileSessionResponse>> Login(LoginCommand command, CancellationToken ct) =>
        MobileSessionResponse.From(await Sender.Send(command, ct));

    [HttpPost("external")]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<MobileSessionResponse>>
        External(ExternalLoginCommand command, CancellationToken ct) =>
        MobileSessionResponse.From(await Sender.Send(command, ct));

    [HttpPost("refresh")]
    [EnableRateLimiting(RateLimitPolicies.Refresh)]
    public async Task<ActionResult<MobileSessionResponse>>
        Refresh(RefreshTokenRequest request, CancellationToken ct) =>
        MobileSessionResponse.From(await Sender.Send(new RefreshSessionCommand(request.RefreshToken), ct));

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(RefreshTokenRequest request, CancellationToken ct)
    {
        await Sender.Send(new LogoutCommand(request.RefreshToken), ct);
        return NoContent();
    }

    [Authorize(Policy = AuthPolicies.Member)]
    [HttpPatch("me")]
    public async Task<ActionResult<MobileProfileResponse>> UpdateMe(UpdateProfileRequest request, CancellationToken ct)
    {
        var result = await Sender.Send(
            new UpdateProfileCommand(
                CurrentUserId, request.Name, request.Surname, request.Phone, request.CurrentPassword,
                request.NewPassword), ct);
        return new MobileProfileResponse(result.User, result.Session is null ? null : TokenPair.From(result.Session));
    }
}

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record TokenPair(string AccessToken, string RefreshToken)
{
    public static TokenPair From(AuthSession session) => new(session.AccessToken, session.RefreshToken);
}

public sealed record MobileSessionResponse(UserDto User, TokenPair Tokens)
{
    public static MobileSessionResponse From(AuthSession session) => new(session.User, TokenPair.From(session));
}

public sealed record MobileProfileResponse(UserDto User, TokenPair? Tokens);