using System.Net;
using System.Net.Http.Json;

namespace WineMatch.Catalog.Clients;

/// <summary>
/// Base of the clients of the open sources: a 429 is retried after its Retry-After, a 5xx with a growing pause, both
/// a few times and never longer than <see cref="MaxWait"/>. A final failure throws <see cref="HttpRequestException"/>
/// with the status, so a half import never looks complete.
/// </summary>
public abstract class ExternalApiClientBase
{
    private const int MaxAttempts = 4;
    private static readonly TimeSpan FirstPause = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan MaxWait = TimeSpan.FromMinutes(1);

    private readonly HttpClient _http;

    protected ExternalApiClientBase(HttpClient http)
    {
        _http = http;
    }

    protected async Task<T> GetJsonAsync<T>(string url, CancellationToken ct)
    {
        var pause = FirstPause;
        for (var attempt = 1; ; attempt++)
        {
            using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<T>(ct)
                    ?? throw new InvalidDataException($"Empty answer from {_http.BaseAddress}.");
            }

            if (attempt >= MaxAttempts || !IsRetried(response.StatusCode))
            {
                throw new HttpRequestException($"{_http.BaseAddress} answered {(int)response.StatusCode}.", null, response.StatusCode);
            }

            var wait = response.Headers.RetryAfter?.Delta ?? pause;
            await Task.Delay(wait < MaxWait ? wait : MaxWait, ct);
            pause *= 2;
        }
    }

    private static bool IsRetried(HttpStatusCode status)
    {
        return status == HttpStatusCode.TooManyRequests || (int)status >= 500;
    }
}
