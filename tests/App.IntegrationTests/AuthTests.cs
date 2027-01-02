using System.Net;
using System.Net.Http.Json;
using App.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;

namespace App.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class AuthTests(ApiFactory api)
{
    [Fact]
    public async Task Sign_up_needs_the_mailed_link_before_the_first_login()
    {
        var client = api.NewClient();
        var login = new { email = ApiFactory.NewEmail(), password = ApiFactory.Password };

        var register = await client.PostAsJsonAsync("/api/v1/auth/register", login);
        Assert.Equal(HttpStatusCode.Accepted, register.StatusCode);
        await (await client.PostAsJsonAsync("/api/v1/auth/login", login))
            .ShouldFailAsync(HttpStatusCode.Forbidden, "email_not_verified");

        await api.RunJobsAsync();
        var link = new { token = api.Emails.LastTokenTo(login.email) };
        (await client.PostAsJsonAsync("/api/v1/auth/verify-email", link)).EnsureSuccessStatusCode();

        // The link signed the browser in: the cookies are set.
        var me = await (await client.GetAsync("/api/v1/auth/me")).JsonAsync();
        Assert.Equal(login.email, me.GetProperty("email").GetString());

        // A link works once.
        await (await client.PostAsJsonAsync("/api/v1/auth/verify-email", link))
            .ShouldFailAsync(HttpStatusCode.BadRequest, "invalid_token");
    }

    [Fact]
    public async Task Login_does_not_reveal_whether_the_address_exists()
    {
        var (_, user) = await api.SignUpAsync();
        var client = api.NewClient();

        await (await client.PostAsJsonAsync("/api/v1/auth/login", new { email = user.Email, password = "wrong-one" }))
            .ShouldFailAsync(HttpStatusCode.Unauthorized, "invalid_credentials");
        await (await client.PostAsJsonAsync("/api/v1/auth/login",
                new { email = ApiFactory.NewEmail(), password = "wrong-one" }))
            .ShouldFailAsync(HttpStatusCode.Unauthorized, "invalid_credentials");
    }

    [Fact]
    public async Task A_stolen_refresh_token_ends_the_whole_session()
    {
        var (_, user) = await api.SignUpAsync();
        var client = api.NewClient();
        var session = await (await client.PostAsJsonAsync("/api/v1/auth/mobile/login",
            new { email = user.Email, password = ApiFactory.Password })).JsonAsync();
        var stolen = session.GetProperty("tokens").GetProperty("refreshToken").GetString();

        var refreshed = await (await RefreshAsync(client, stolen)).JsonAsync();
        var current = refreshed.GetProperty("tokens").GetProperty("refreshToken").GetString();

        // Past the 10 seconds in which a replay still counts as a race. Moved in the database: no waiting.
        await api.WithDbAsync(db => db.RefreshTokens
            .Where(t => t.UserId == user.Id && t.UsedAt != null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, t => t.UsedAt!.Value.AddMinutes(-1))));

        await (await RefreshAsync(client, stolen)).ShouldFailAsync(HttpStatusCode.Unauthorized,
            "invalid_refresh_token");
        // The owner's own, unused token dies with it: nobody can tell which of the two is the thief.
        await (await RefreshAsync(client, current)).ShouldFailAsync(HttpStatusCode.Unauthorized,
            "invalid_refresh_token");
    }

    [Fact]
    public async Task Guessing_passwords_runs_into_the_rate_limit()
    {
        var client = api.NewClient();
        var guess = new { email = ApiFactory.NewEmail(), password = "wrong-one" };

        for (var i = 0; i < 10; i++)
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await client.PostAsJsonAsync("/api/v1/auth/login", guess)).StatusCode);

        await (await client.PostAsJsonAsync("/api/v1/auth/login", guess))
            .ShouldFailAsync(HttpStatusCode.TooManyRequests, "too_many_requests");
    }

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string? refreshToken) =>
        client.PostAsJsonAsync("/api/v1/auth/mobile/refresh", new { refreshToken });
}