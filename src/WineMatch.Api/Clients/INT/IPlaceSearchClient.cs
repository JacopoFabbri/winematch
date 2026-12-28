using WineMatch.Api.Models.Places;

namespace WineMatch.Api.Clients.INT;

/// <summary>City search on OpenStreetMap.</summary>
public interface IPlaceSearchClient
{
    /// <summary>
    /// Cities, towns and villages matching <paramref name="text"/>. Throws <c>PLACE_SEARCH_UNAVAILABLE</c> (503) when
    /// the search does not answer.
    /// </summary>
    Task<IReadOnlyList<Place>> SearchCitiesAsync(string text, string language, CancellationToken ct);
}
