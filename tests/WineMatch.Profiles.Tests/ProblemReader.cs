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

    /// <summary>The keys of the field problems of a VALIDATION_FAILED answer.</summary>
    public static async Task<IReadOnlyList<string>> ProblemKeysAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var keys = new List<string>();
        if (body.TryGetProperty("problems", out var problems))
        {
            foreach (var problem in problems.EnumerateArray())
            {
                keys.Add(problem.GetProperty("key").GetString()!);
            }
        }

        return keys;
    }
}
