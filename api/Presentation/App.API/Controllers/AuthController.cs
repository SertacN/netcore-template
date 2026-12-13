using App.API.Auth;
using App.API.Common;
using App.Application.Common.Exceptions;
using App.Application.Features.Auth;
using App.Application.Features.Auth.Guests;
using App.Application.Features.Auth.Lifecycle;
using App.Application.Features.Auth.PasswordReset;
using App.Application.Features.Auth.Profile;
using App.Application.Features.Auth.Registration;
using App.Application.Features.Auth.Session;
using App.Domain.Users;
using App.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace App.API.Controllers;

/// Browser surface: tokens travel ONLY as httpOnly cookies, never in a response body.
[Route("api/v1/auth")]
public sealed class AuthController(IOptions<JwtOptions> jwt, IWebHostEnvironment environment) : ApiControllerBase
{
    private bool SecureCookies => !environment.IsDevelopment();

    // These four return no tokens, so mobile apps use them too.
    // 202 Accepted: the work (a mail) happens after the answer.
    [HttpPost("register")]
    [EnableRateLimiting(RateLimitPolicies.Register)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Register(RegisterCommand command, CancellationToken ct)
    {
        await Sender.Send(command, ct);
        return Accepted();
    }

    [HttpPost("resend-verification")]
    [EnableRateLimiting(RateLimitPolicies.AccountEmails)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ResendVerification(ResendVerificationCommand command, CancellationToken ct)
    {
        await Sender.Send(command, ct);
        return Accepted();
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting(RateLimitPolicies.AccountEmails)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordCommand command, CancellationToken ct)
    {
        await Sender.Send(command, ct);
        return Accepted();
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting(RateLimitPolicies.MailLinks)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(ResetPasswordCommand command, CancellationToken ct)
    {
        await Sender.Send(command, ct);
        return NoContent();
    }

    // First launch without an account: a guest session (cookies), no questions asked.
    [HttpPost("guest")]
    [EnableRateLimiting(RateLimitPolicies.Guest)]
    public async Task<ActionResult<UserDto>> Guest(CancellationToken ct) =>
        StartSession(await Sender.Send(new CreateGuestCommand(), ct));

    // The mailed link opens the frontend, which posts the token here: confirmed and signed in.
    [HttpPost("verify-email")]
    [EnableRateLimiting(RateLimitPolicies.MailLinks)]
    public async Task<ActionResult<UserDto>> VerifyEmail(VerifyEmailCommand command, CancellationToken ct) =>
        StartSession(await Sender.Send(command with { GuestRefreshToken = SessionCookie }, ct));

    // The link of the "reactivate your account" mail: ends a dated suspension and signs in.
    [HttpPost("reactivate")]
    [EnableRateLimiting(RateLimitPolicies.MailLinks)]
    public async Task<ActionResult<UserDto>> Reactivate(ReactivateAccountCommand command, CancellationToken ct) =>
        StartSession(await Sender.Send(command, ct));

    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<UserDto>> Login(LoginCommand command, CancellationToken ct) =>
        StartSession(await Sender.Send(command with { GuestRefreshToken = SessionCookie }, ct));

    // Google / Apple: the browser got an ID token from the provider's own sign-in window.
    [HttpPost("external")]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<UserDto>> External(ExternalLoginCommand command, CancellationToken ct) =>
        StartSession(await Sender.Send(command with { GuestRefreshToken = SessionCookie }, ct));

    [HttpPost("refresh")]
    [EnableRateLimiting(RateLimitPolicies.Refresh)]
    public async Task<ActionResult<UserDto>> Refresh(CancellationToken ct)
    {
        var refreshToken = Request.Cookies[AuthCookies.RefreshToken]
                           ?? throw new UnauthorizedException("invalid_refresh_token");
        return StartSession(await Sender.Send(new RefreshSessionCommand(refreshToken), ct));
    }

    // Anonymous on purpose: signing out must work even with an expired access token.
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await Sender.Send(new LogoutCommand(Request.Cookies[AuthCookies.RefreshToken]), ct);
        AuthCookies.Clear(Response, SecureCookies);
        return NoContent();
    }

    // Serves mobile too: the JWT handler also accepts "Authorization: Bearer".
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me(CancellationToken ct) =>
        await Sender.Send(new GetMeQuery(CurrentUserId), ct);

    [Authorize(Policy = AuthPolicies.Member)]
    [HttpPatch("me")]
    public async Task<ActionResult<UserDto>> UpdateMe(UpdateProfileRequest request, CancellationToken ct)
    {
        var result = await Sender.Send(
            new UpdateProfileCommand(
                CurrentUserId, request.Name, request.Surname, request.Phone, request.CurrentPassword,
                request.NewPassword), ct);
        if (result.Session is not null)
            StartSession(result.Session);
        return result.User;
    }

    // Mobile apps call these two as well (with the Bearer header): they return no tokens.
    // Signs out everywhere. Coming back: just sign in, or wait for the date.
    [Authorize(Policy = AuthPolicies.Member)]
    [HttpPost("me/suspend")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Suspend(SuspendAccountRequest request, CancellationToken ct)
    {
        await Sender.Send(new SuspendAccountCommand(CurrentUserId, request.Until), ct);
        AuthCookies.Clear(Response, SecureCookies);
        return NoContent();
    }

    // Starts the 30 days and signs out everywhere; signing in before they are over cancels it.
    // POST, not DELETE: the confirmation travels in a body, and some proxies drop DELETE bodies.
    // The login budget: a stolen session must not become a password-guessing machine.
    [Authorize]
    [HttpPost("me/delete")]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteMe(DeleteAccountRequest request, CancellationToken ct)
    {
        await Sender.Send(
            new DeleteAccountCommand(CurrentUserId, request.Password, request.Provider, request.IdToken), ct);
        AuthCookies.Clear(Response, SecureCookies);
        return NoContent();
    }

    // The refresh cookie of whoever is signed in on this browser. GuestAdoption looks at it
    // only if it is a guest's; a member's is ignored. The body cannot override it.
    private string? SessionCookie => Request.Cookies[AuthCookies.RefreshToken];

    private UserDto StartSession(AuthSession session)
    {
        AuthCookies.Set(Response, session.AccessToken, session.RefreshToken, jwt.Value, session.User.IsGuest,
            SecureCookies);
        return session.User;
    }
}

/// The body of PATCH /me. The user id is NOT in it: it comes from the token, never from the client.
public sealed record UpdateProfileRequest(
    string? Name,
    string? Surname,
    string? Phone,
    string? CurrentPassword,
    string? NewPassword);

/// Until: omitted = until the next sign-in.
public sealed record SuspendAccountRequest(DateTimeOffset? Until);

/// Password, or (for a Google / Apple account without one) Provider + a fresh IdToken.
public sealed record DeleteAccountRequest(string? Password, LoginProvider? Provider, string? IdToken);