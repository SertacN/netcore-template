using App.Application.Common.Abstractions;
using Microsoft.Extensions.Options;

namespace App.Infrastructure.Links;

/// The frontend owns these pages: they read ?token= and call the API.
/// A mobile app can catch the same URLs as universal links / app links.
internal sealed class FrontendLinks(IOptions<FrontendOptions> options) : IFrontendLinks
{
    public string VerifyEmail(string token) => Link("verify-email", token);
    public string ResetPassword(string token) => Link("reset-password", token);
    public string ReactivateAccount(string token) => Link("reactivate-account", token);

    private string Link(string page, string token) =>
        $"{options.Value.BaseUrl.TrimEnd('/')}/{page}?token={Uri.EscapeDataString(token)}";
}