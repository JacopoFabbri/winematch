using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Catalog;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Controllers;

/// <summary>Review queue: the drinks proposed by users and those imported from the open sources.</summary>
[ApiController]
[Route("api/v1/admin/drinks")]
[Authorize(Policy = WineMatchPolicies.Admin)]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class AdminDrinksController : V1ControllerBase
{
    private readonly ICatalogClient _catalog;
    private readonly ISourceRemovalService _sources;
    private readonly IV1Mapper _mapper;

    public AdminDrinksController(ICatalogClient catalog, ISourceRemovalService sources, IV1Mapper mapper)
    {
        _catalog = catalog;
        _sources = sources;
        _mapper = mapper;
    }

    [HttpGet("pending")]
    /// <summary><paramref name="origin"/>: "User", "Import" or nothing for both; another value is VALIDATION_FAILED.</summary>
    public async Task<DrinkPageResult> ListPending([FromQuery] string? origin, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _mapper.ToDrinkPage(await _catalog.ListPendingAsync(origin, page, pageSize, ct));
    }

    /// <summary>Label photos of imported drinks given up after three failed downloads.</summary>
    [HttpGet("label-images/failed")]
    public async Task<LabelImageFailuresResult> CountFailedLabelImages(CancellationToken ct)
    {
        return new LabelImageFailuresResult((await _catalog.CountFailedLabelImagesAsync(ct)).Count);
    }

    /// <summary>Puts them back in the queue: the gateway downloads them again at its next round.</summary>
    [HttpPost("label-images/failed/requeue")]
    public async Task<LabelImageFailuresResult> RequeueFailedLabelImages(CancellationToken ct)
    {
        return new LabelImageFailuresResult((await _catalog.RequeueFailedLabelImagesAsync(ct)).Count);
    }

    /// <summary>
    /// End of the licence of an open source ("OpenFoodFacts", "Wikidata"): no more imports, its photos and the drinks
    /// nobody uses are deleted. The body carries the phrase "REMOVE &lt;source&gt;"; repeat it until it is complete.
    /// </summary>
    [HttpPost("sources/{source}/removal")]
    public Task<SourceRemovalResult> RemoveSource(string source, RemoveSourceV1Request request, CancellationToken ct)
    {
        return _sources.RemoveAsync(source, request.Confirmation, ct);
    }

    /// <summary>Corrects a drink before approving it.</summary>
    [HttpPut("{id:guid}")]
    public async Task<DrinkResult> Correct(Guid id, CorrectDrinkV1Request request, CancellationToken ct)
    {
        return _mapper.ToDrink(await _catalog.CorrectAsync(id, new CatalogCorrectRequest(request.Category, request.Name, request.Producer, request.Country), ct));
    }

    [HttpPost("{id:guid}/review")]
    public async Task<DrinkResult> Review(Guid id, ReviewDrinkV1Request request, CancellationToken ct)
    {
        return _mapper.ToDrink(await _catalog.ReviewAsync(id, new CatalogReviewRequest(request.Decision), ct));
    }
}
