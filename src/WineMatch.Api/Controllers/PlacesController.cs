using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Security;

namespace WineMatch.Api.Controllers;

/// <summary>City and venue search on OpenStreetMap, for the profile, the pool filters and the posts.</summary>
[ApiController]
[Route("api/v1/places")]
[EnableRateLimiting(RateLimitPolicies.PlaceSearch)]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class PlacesController : V1ControllerBase
{
    /// <summary>Shorter texts match too many places to be useful and waste the shared search.</summary>
    private const int MinQueryLength = 2;

    private const int MaxQueryLength = 100;

    private readonly IPlaceSearchClient _places;
    private readonly IV1Mapper _mapper;
    private readonly ISocialV1Mapper _social;

    public PlacesController(IPlaceSearchClient places, IV1Mapper mapper, ISocialV1Mapper social)
    {
        _places = places;
        _mapper = mapper;
        _social = social;
    }

    [HttpGet("cities")]
    public async Task<IReadOnlyList<PlaceResult>> SearchCities([FromQuery] string? q, [FromQuery] string? lang, CancellationToken ct)
    {
        var text = q?.Trim() ?? string.Empty;
        if (text.Length < MinQueryLength || text.Length > MaxQueryLength)
        {
            return [];
        }

        var places = await _places.SearchCitiesAsync(text, lang ?? string.Empty, ct);
        return places.Select(_mapper.ToPlace).ToList();
    }

    /// <summary>Venues for a tasting post; <paramref name="lat"/> and <paramref name="lon"/> bring the near ones first.</summary>
    [HttpGet("venues")]
    public async Task<IReadOnlyList<VenueResult>> SearchVenues([FromQuery] string? q, [FromQuery] string? lang, [FromQuery] double? lat, [FromQuery] double? lon, CancellationToken ct)
    {
        var text = q?.Trim() ?? string.Empty;
        if (text.Length < MinQueryLength || text.Length > MaxQueryLength)
        {
            return [];
        }

        var venues = await _places.SearchVenuesAsync(text, lang ?? string.Empty, lat, lon, ct);
        return venues.Select(_social.ToVenue).ToList();
    }
}
