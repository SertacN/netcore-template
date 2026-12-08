using App.Infrastructure.Auth;

namespace App.API.Auth;

/// The one place auth cookies are written, so no endpoint can forget a flag.
public static class AuthCookies
{
    public const string AccessToken = "access_token";
    public const string RefreshToken = "refresh_token";

    // The refresh cookie only goes to /api/v1/auth/*: a cookie that is not sent cannot leak.
    private const string RefreshPath = "/api/v1/auth";

    public static void Set(HttpResponse response, string accessToken, string refreshToken, JwtOptions jwt, bool guest,
        bool secure)
    {
        response.Cookies.Append(AccessToken, accessToken, Options("/", jwt.AccessTokenLifetime, secure));
        response.Cookies.Append(RefreshToken, refreshToken,
            Options(RefreshPath, jwt.RefreshTokenLifetimeFor(guest), secure));
    }

    /// Path and flags must match what was set, or the browser keeps the old cookie.
    public static void Clear(HttpResponse response, bool secure)
    {
        response.Cookies.Delete(AccessToken, Options("/", null, secure));
        response.Cookies.Delete(RefreshToken, Options(RefreshPath, null, secure));
    }

    private static CookieOptions Options(string path, TimeSpan? maxAge, bool secure) => new()
    {
        HttpOnly = true, // JavaScript cannot read it: an XSS bug cannot steal the session
        Secure = secure, // HTTPS only (off in development, which runs on http)
        SameSite = SameSiteMode.Lax, // blocks the cross-site POSTs that CSRF needs
        Path = path,
        MaxAge = maxAge,
        IsEssential = true,
    };
}