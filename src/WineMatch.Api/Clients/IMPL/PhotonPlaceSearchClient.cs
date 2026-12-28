using System.Globalization;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Places;
using WineMatch.Api.Options;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Clients.IMPL;

/// <summary>
/// Photon (komoot) with the <c>city</c> layer. Answers are cached by language and normalized text: the public
/// instance is shared, and people type the same city names over and over.
/// </summary>
public sealed class PhotonPlaceSearchClient : IPlaceSearchClient
{
    /// <summary>Languages Photon can answer in; any other uses the local names ("default").</summary>
    private static readonly HashSet<string> PhotonLanguages = new(StringComparer.Ordinal) { "en", "de", "fr" };

    private const string DefaultLanguage = "default";

    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly IOptions<PlaceSearchOptions> _options;

    public PhotonPlaceSearchClient(HttpClient http, IMemoryCache cache, IOptions<PlaceSearchOptions> options)
    {
        _http = http;
        _cache = cache;
        _options = options;
    }

    public async Task<IReadOnlyList<Place>> SearchCitiesAsync(string text, string language, CancellationToken ct)
    {
        var lang = PhotonLanguages.Contains(language) ? language : DefaultLanguage;
        var key = "photon:" + lang + ":" + text.Trim().ToLowerInvariant();
        if (_cache.TryGetValue(key, out IReadOnlyList<Place>? cached) && cached is not null)
        {
            return cached;
        }

        var places = await FetchAsync(text.Trim(), lang, ct);
        _cache.Set(key, places, _options.Value.CacheDuration);
        return places;
    }

    private async Task<IReadOnlyList<Place>> FetchAsync(string text, string lang, CancellationToken ct)
    {
        var limit = _options.Value.Limit.ToString(CultureInfo.InvariantCulture);
        var url = "api/?layer=city&limit=" + limit + "&lang=" + lang + "&q=" + Uri.EscapeDataString(text);
        try
        {
            var response = await _http.GetFromJsonAsync<PhotonResponse>(url, ct);
            var places = new List<Place>();
            foreach (var feature in response?.Features ?? [])
            {
                if (Place.From(feature) is { } place)
                {
                    places.Add(place);
                }
            }

            return places;
        }
        catch (HttpRequestException ex)
        {
            throw new WineMatchException(ErrorCodes.PlaceSearchUnavailable, "The city search did not answer.", StatusCodes.Status503ServiceUnavailable, innerException: ex);
        }
        catch (Polly.Timeout.TimeoutRejectedException ex)
        {
            throw new WineMatchException(ErrorCodes.PlaceSearchUnavailable, "The city search timed out.", StatusCodes.Status503ServiceUnavailable, innerException: ex);
        }
        catch (Polly.CircuitBreaker.BrokenCircuitException ex)
        {
            throw new WineMatchException(ErrorCodes.PlaceSearchUnavailable, "The city search is failing.", StatusCodes.Status503ServiceUnavailable, innerException: ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new WineMatchException(ErrorCodes.PlaceSearchUnavailable, "The city search timed out.", StatusCodes.Status503ServiceUnavailable, innerException: ex);
        }
    }
}
