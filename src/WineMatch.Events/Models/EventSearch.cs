namespace WineMatch.Events.Models;

/// <summary>Filters of the Events section: all optional; <see cref="To"/> is the last day included.</summary>
public sealed record EventSearch(string? CountryCode, string? CityOsmId, DateOnly? From, DateOnly? To, EventCursor? After, int Limit)
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 50;

    public static EventSearch Create(string? countryCode, string? cityOsmId, DateOnly? from, DateOnly? to, EventCursor? after, int? limit)
    {
        var country = string.IsNullOrWhiteSpace(countryCode) ? null : countryCode.Trim().ToUpperInvariant();
        var city = string.IsNullOrWhiteSpace(cityOsmId) ? null : cityOsmId.Trim();
        return new EventSearch(country, city, from, to, after, Math.Clamp(limit ?? DefaultLimit, 1, MaxLimit));
    }
}
