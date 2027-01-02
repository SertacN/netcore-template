using System.Net;
using System.Text.Json;

namespace App.IntegrationTests.Support;

public static class HttpResponseExtensions
{
    /// Through a string, not a stream: a test may read the same body twice.
    public static async Task<JsonElement> JsonAsync(this HttpResponseMessage response) =>
        JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());

    /// Checks the status AND the stable "code" of an error answer: clients switch on both.
    public static async Task ShouldFailAsync(this HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, (await response.JsonAsync()).GetProperty("code").GetString());
    }
}