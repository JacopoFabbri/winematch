using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using WineMatch.ServiceDefaults.Errors;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace WineMatch.ServiceDefaults.Clients;

/// <summary>
/// Base of the typed clients towards other services of the solution. A downstream ProblemDetails becomes a
/// <see cref="WineMatchException"/> with the same code, status and extensions, so the gateway forwards it
/// unchanged; an unreachable service becomes <see cref="ErrorCodes.ServiceUnavailable"/> (503).
/// </summary>
public abstract class DownstreamClient
{
    private const string DetailMember = "detail";

    /// <summary>Members of a ProblemDetails that are not copied as extensions.</summary>
    private static readonly HashSet<string> StandardMembers = new(StringComparer.Ordinal)
    {
        "type", "title", "status", DetailMember, "instance", ProblemDetailsExtensionKeys.Code, ProblemDetailsExtensionKeys.TraceId,
    };

    private readonly HttpClient _http;

    /// <summary>Web defaults plus enums as strings, matching what the services write.</summary>
    protected static JsonSerializerOptions JsonOptions { get; } = CreateJsonOptions();

    protected DownstreamClient(HttpClient http)
    {
        _http = http;
    }

    /// <summary>"&amp;name=a&amp;name=b" (escaped), or empty: a repeated query parameter.</summary>
    protected static string RepeatedQuery(string name, IReadOnlyList<string>? values)
    {
        var query = new System.Text.StringBuilder();
        foreach (var value in values ?? [])
        {
            query.Append('&').Append(name).Append('=').Append(Uri.EscapeDataString(value));
        }

        return query.ToString();
    }

    protected async Task<T> GetAsync<T>(string path, CancellationToken ct)
    {
        using var response = await SendAsync(() => _http.GetAsync(path, ct), ct);
        return await ReadAsync<T>(response, ct);
    }

    protected async Task<TResult> PostAsync<TBody, TResult>(string path, TBody body, CancellationToken ct)
    {
        using var response = await SendAsync(() => _http.PostAsJsonAsync(path, body, JsonOptions, ct), ct);
        return await ReadAsync<TResult>(response, ct);
    }

    protected async Task PostAsync<TBody>(string path, TBody body, CancellationToken ct)
    {
        using var response = await SendAsync(() => _http.PostAsJsonAsync(path, body, JsonOptions, ct), ct);
    }

    /// <summary>A post without a body (a command on the resource of the path).</summary>
    protected async Task PostAsync(string path, CancellationToken ct)
    {
        using var response = await SendAsync(() => _http.PostAsync(path, null, ct), ct);
    }

    /// <summary>Posts a body that is not JSON (e.g. an uploaded file as <c>application/octet-stream</c>).</summary>
    protected async Task<TResult> PostContentAsync<TResult>(string path, HttpContent content, CancellationToken ct)
    {
        using var response = await SendAsync(() => _http.PostAsync(path, content, ct), ct);
        return await ReadAsync<TResult>(response, ct);
    }

    protected async Task<TResult> PutAsync<TBody, TResult>(string path, TBody body, CancellationToken ct)
    {
        using var response = await SendAsync(() => _http.PutAsJsonAsync(path, body, JsonOptions, ct), ct);
        return await ReadAsync<TResult>(response, ct);
    }

    protected async Task PutAsync<TBody>(string path, TBody body, CancellationToken ct)
    {
        using var response = await SendAsync(() => _http.PutAsJsonAsync(path, body, JsonOptions, ct), ct);
    }

    protected async Task DeleteAsync(string path, CancellationToken ct)
    {
        using var response = await SendAsync(() => _http.DeleteAsync(path, ct), ct);
    }

    /// <summary>A delete that answers with a body (e.g. what the caller still has to clean up).</summary>
    protected async Task<TResult> DeleteAsync<TResult>(string path, CancellationToken ct)
    {
        using var response = await SendAsync(() => _http.DeleteAsync(path, ct), ct);
        return await ReadAsync<TResult>(response, ct);
    }

    private static async Task<HttpResponseMessage> SendAsync(Func<Task<HttpResponseMessage>> send, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await send();
        }
        catch (Exception ex) when (IsUnreachable(ex, ct))
        {
            throw new WineMatchException(
                ErrorCodes.ServiceUnavailable, "Downstream service unreachable.", StatusCodes.Status503ServiceUnavailable, innerException: ex);
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            throw await ToExceptionAsync(response, ct);
        }
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct)
        ?? throw new InvalidDataException($"Empty body from {response.RequestMessage?.RequestUri}.");
    }

    internal static async Task<WineMatchException> ToExceptionAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var status = (int)response.StatusCode;
        var problem = await TryReadProblemAsync(response, ct);

        var code = StringMember(problem, ProblemDetailsExtensionKeys.Code) ?? ProblemDetailsConfigurator.CodeForStatus(status);
        var detail = StringMember(problem, DetailMember) ?? $"Downstream call failed with status {status}.";
        return new WineMatchException(code, detail, status, ExtensionsOf(problem));
    }

    private static async Task<JsonElement?> TryReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var element = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, ct);
            return element.ValueKind == JsonValueKind.Object ? element : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? StringMember(JsonElement? problem, string name)
    {
        return problem is { } p && p.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private static Dictionary<string, object?> ExtensionsOf(JsonElement? problem)
    {
        var extensions = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (problem is not { } p)
        {
            return extensions;
        }

        foreach (var property in p.EnumerateObject())
        {
            if (StandardMembers.Contains(property.Name))
            {
                continue;
            }

            extensions[property.Name] = property.Value.Clone();
        }

        return extensions;
    }

    private static bool IsUnreachable(Exception ex, CancellationToken ct)
    {
        return ex switch
        {
            HttpRequestException { StatusCode: null } => true,
            TimeoutRejectedException or BrokenCircuitException => true,
            TaskCanceledException => !ct.IsCancellationRequested,
            _ => false,
        };
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
