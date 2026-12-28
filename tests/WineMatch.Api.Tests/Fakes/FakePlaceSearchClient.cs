using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Places;

namespace WineMatch.Api.Tests.Fakes;

public sealed class FakePlaceSearchClient : IPlaceSearchClient
{
    public List<string> Queries { get; } = [];

    public Task<IReadOnlyList<Place>> SearchCitiesAsync(string text, string language, CancellationToken ct)
    {
        lock (Queries)
        {
            Queries.Add(text);
        }

        IReadOnlyList<Place> places = [new Place("R44915", "Milano", "Lombardia", "Italia", "IT", 45.46, 9.19)];
        return Task.FromResult(places);
    }

    public Task<IReadOnlyList<Venue>> SearchVenuesAsync(string text, string language, double? latitude, double? longitude, CancellationToken ct)
    {
        IReadOnlyList<Venue> venues = [new Venue("N42", "Enoteca Centrale", "Milano", "IT", 45.46, 9.19, "wine")];
        return Task.FromResult(venues);
    }
}
