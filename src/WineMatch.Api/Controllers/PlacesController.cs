using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Controllers;

/// <summary>City search on OpenStreetMap, for the profile (and later the pool filters).</summary>
[ApiController]
[Route("api/v1/places")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class PlacesController : V1ControllerBase
{
    /// <summary>Shorter texts match too many places to be useful and waste the shared search.</summary>
    private const int MinQueryLength = 2;

    private const int MaxQueryLength = 100;

    private readonly IPlaceSearchClient _places;
    private readonly IV1Mapper _mapper;

    public PlacesController(IPlaceSearchClient places, IV1Mapper mapper)
    {
        _places = places;
        _mapper = mapper;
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
}
