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
/// Photon (komoot): cities and venues. Answers are cached by language, normalized text and, for the venues, rounded
/// position: the public instance is shared, and people type the same names over and over.
/// </summary>
public sealed class PhotonPlaceSearchClient : IPlaceSearchClient
{
    /// <summary>Languages Photon can answer in; any other uses the local names ("default").</summary>
    private static readonly HashSet<string> PhotonLanguages = new(StringComparer.Ordinal) { "en", "de", "fr" };

    private const string DefaultLanguage = "default";

    /// <summary>About one kilometre: enough to put the near venues first, and close searches share the cached answer.</summary>
    private const int PositionDecimals = 2;

    /// <summary>The kinds of venue a tasting happens in (Photon joins several <c>osm_tag</c> filters with "or").</summary>
    private const string VenueTags = "&osm_tag=amenity:bar&osm_tag=amenity:pub&osm_tag=amenity:restaurant&osm_tag=amenity:cafe"
        + "&osm_tag=amenity:biergarten&osm_tag=shop:wine&osm_tag=shop:alcohol&osm_tag=shop:beverages&osm_tag=craft:winery"
        + "&osm_tag=craft:brewery&osm_tag=craft:distillery&osm_tag=tourism:wine_cellar";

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
        var key = "photon:city:" + lang + ":" + text.Trim().ToLowerInvariant();
        if (_cache.TryGetValue(key, out IReadOnlyList<Place>? cached) && cached is not null)
        {
            return cached;
        }

        var limit = _options.Value.Limit.ToString(CultureInfo.InvariantCulture);
        var url = "api/?layer=city&limit=" + limit + "&lang=" + lang + "&q=" + Uri.EscapeDataString(text.Trim());
        var places = new List<Place>();
        foreach (var feature in await FetchAsync(url, ct))
        {
            if (Place.From(feature) is { } place)
            {
                places.Add(place);
            }
        }

        _cache.Set(key, (IReadOnlyList<Place>)places, _options.Value.CacheDuration);
        return places;
    }

    public async Task<IReadOnlyList<Venue>> SearchVenuesAsync(string text, string language, double? latitude, double? longitude, CancellationToken ct)
    {
        var lang = PhotonLanguages.Contains(language) ? language : DefaultLanguage;
        var position = PositionQuery(latitude, longitude);
        var key = "photon:venue:" + lang + ":" + position + ":" + text.Trim().ToLowerInvariant();
        if (_cache.TryGetValue(key, out IReadOnlyList<Venue>? cached) && cached is not null)
        {
            return cached;
        }

        var limit = _options.Value.Limit.ToString(CultureInfo.InvariantCulture);
        var url = "api/?limit=" + limit + "&lang=" + lang + "&q=" + Uri.EscapeDataString(text.Trim()) + VenueTags + position;
        var venues = new List<Venue>();
        foreach (var feature in await FetchAsync(url, ct))
        {
            if (Venue.From(feature) is { } venue)
            {
                venues.Add(venue);
            }
        }

        _cache.Set(key, (IReadOnlyList<Venue>)venues, _options.Value.CacheDuration);
        return venues;
    }

    private static string PositionQuery(double? latitude, double? longitude)
    {
        if (latitude is not { } lat || longitude is not { } lon)
        {
            return string.Empty;
        }

        return "&lat=" + Math.Round(lat, PositionDecimals).ToString(CultureInfo.InvariantCulture)
            + "&lon=" + Math.Round(lon, PositionDecimals).ToString(CultureInfo.InvariantCulture);
    }

    private async Task<IReadOnlyList<PhotonFeature>> FetchAsync(string url, CancellationToken ct)
    {
        try
        {
            var response = await _http.GetFromJsonAsync<PhotonResponse>(url, ct);
            return response?.Features ?? [];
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
