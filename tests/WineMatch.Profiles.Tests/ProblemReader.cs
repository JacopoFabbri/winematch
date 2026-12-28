using System.Net.Http.Json;
using System.Text.Json;

namespace WineMatch.Profiles.Tests;

internal static class ProblemReader
{
    public static async Task<string?> CodeAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return body.TryGetProperty("code", out var code) ? code.GetString() : null;
    }
}
