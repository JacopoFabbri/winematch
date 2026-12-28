using System.Net.Http.Json;
using System.Text.Json;

namespace WineMatch.Social.Tests;

internal static class ProblemReader
{
    public static async Task<string?> CodeAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return body.TryGetProperty("code", out var code) ? code.GetString() : null;
    }

    public static async Task<List<string>> ProblemsAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var problems = new List<string>();
        foreach (var problem in body.GetProperty("problems").EnumerateArray())
        {
            problems.Add(problem.GetProperty("key").GetString() + ":" + problem.GetProperty("code").GetString());
        }

        return problems;
    }
}
